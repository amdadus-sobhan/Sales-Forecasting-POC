using System.Globalization;
using SalesForecasting.Poc.Data;
using SalesForecasting.Poc.Models;
using SalesForecasting.Poc.Services;

namespace SalesForecasting.Poc.Endpoints;

public static class SalesEndpoints
{
    public static WebApplication MapSalesEndpoints(this WebApplication app)
    {
        app.MapGet("/api/sales", (SalesRepository repository) => Results.Ok(repository.GetAll()));
        app.MapPost("/api/sales", (SalesEntryRequest request, SalesRepository repository) =>
        {
            if (!DateOnly.TryParseExact(request.Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var month))
                return Results.BadRequest(new { error = "Choose a valid month." });
            if (!double.IsFinite(request.Sales) || request.Sales < 0 || request.Sales > float.MaxValue)
                return Results.BadRequest(new { error = "Sales must be a non-negative number." });

            repository.Upsert(new HistoryPoint(month, (float)request.Sales));
            return Results.Ok(new { message = "Sales entry saved." });
        });
        app.MapDelete("/api/sales/{month}", (string month, SalesRepository repository) =>
        {
            if (!DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsedMonth))
                return Results.BadRequest(new { error = "Month must use yyyy-MM format." });
            repository.Delete(parsedMonth);
            return Results.NoContent();
        });
        app.MapDelete("/api/sales", (SalesRepository repository) =>
        {
            repository.Clear();
            return Results.NoContent();
        });
        app.MapGet("/api/forecast", (int? horizon, SalesForecastService service) =>
        {
            try { return Results.Ok(service.GetForecast(Math.Clamp(horizon ?? 6, 1, 12))); }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
        });
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
        return app;
    }
}

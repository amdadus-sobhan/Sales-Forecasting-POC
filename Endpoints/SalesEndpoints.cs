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

            var existing = repository.GetAll();
            var monthAlreadyExists = existing.Any(point => point.Month == month);
            var touchesExistingSeries = existing.Length == 0 || monthAlreadyExists ||
                existing.Any(point => point.Month.AddMonths(1) == month || month.AddMonths(1) == point.Month);
            if (!touchesExistingSeries)
            {
                var missingMonth = GetFirstMissingMonth(existing);
                return Results.BadRequest(new
                {
                    error = $"Add monthly records without gaps. The next missing month is {missingMonth:yyyy-MM}."
                });
            }

            repository.Upsert(new HistoryPoint(month, (float)request.Sales));
            return Results.Ok(new { message = "Sales entry saved." });
        });
        app.MapPut("/api/sales/{month}", (string month, SalesUpdateRequest request, SalesRepository repository) =>
        {
            var dateValue = month.Length == 7 ? month + "-01" : month;
            if (!DateOnly.TryParseExact(dateValue, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsedMonth))
                return Results.BadRequest(new { error = "Month must use yyyy-MM format." });
            if (!double.IsFinite(request.Sales) || request.Sales < 0 || request.Sales > float.MaxValue)
                return Results.BadRequest(new { error = "Sales must be a non-negative number." });
            if (!repository.UpdateSales(parsedMonth, (float)request.Sales))
                return Results.NotFound(new { error = "That monthly sales record no longer exists." });
            return Results.Ok(new { message = "Monthly sales updated." });
        });
        app.MapDelete("/api/sales/{month}", (string month, SalesRepository repository) =>
        {
            var dateValue = month.Length == 7 ? month + "-01" : month;
            if (!DateOnly.TryParseExact(dateValue, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsedMonth))
                return Results.BadRequest(new { error = "Month must use yyyy-MM format." });
            repository.Delete(parsedMonth);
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

    private static DateOnly GetFirstMissingMonth(HistoryPoint[] existing)
    {
        var ordered = existing.OrderBy(point => point.Month).ToArray();
        for (var index = 1; index < ordered.Length; index++)
        {
            var next = ordered[index - 1].Month.AddMonths(1);
            if (next < ordered[index].Month)
                return next;
        }
        return ordered[^1].Month.AddMonths(1);
    }
}

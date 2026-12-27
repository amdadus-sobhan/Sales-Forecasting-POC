using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.TimeSeries;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

var dataPath = Path.Combine(app.Environment.ContentRootPath, "Data", "monthly-sales.csv");
var forecastService = new SalesForecastService(dataPath);
app.MapGet("/api/forecast", (int? horizon) => Results.Ok(forecastService.GetForecast(Math.Clamp(horizon ?? 6, 1, 12))));
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.Run();

public sealed class SalesForecastService
{
    private readonly MLContext _ml = new(seed: 42);
    private readonly HistoryPoint[] _history;

    public SalesForecastService(string dataPath)
    {
        _history = File.ReadLines(dataPath).Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(','))
            .Select(parts => new HistoryPoint(
                DateOnly.Parse(parts[0]),
                float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)))
            .ToArray();
        if (_history.Length < 12) throw new InvalidOperationException("At least 12 monthly sales rows are required.");
    }

    public ForecastResponse GetForecast(int horizon)
    {
        var modelRows = _history.Select(point => new SalesData { Sales = point.Sales });
        var view = _ml.Data.LoadFromEnumerable(modelRows);
        var pipeline = _ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(ForecastOutput.ForecastedSales),
            inputColumnName: nameof(SalesData.Sales),
            windowSize: 3,
            seriesLength: Math.Min(12, _history.Length),
            trainSize: _history.Length,
            horizon: horizon,
            confidenceLevel: 0.95f,
            confidenceLowerBoundColumn: nameof(ForecastOutput.LowerBound),
            confidenceUpperBoundColumn: nameof(ForecastOutput.UpperBound));
        var model = pipeline.Fit(view);
        var engine = model.CreateTimeSeriesEngine<SalesData, ForecastOutput>(_ml);
        var prediction = engine.Predict();
        var lastMonth = _history[^1].Month;
        var forecast = Enumerable.Range(0, horizon).Select(i => new ForecastPoint(
            lastMonth.AddMonths(i + 1).ToString("yyyy-MM"),
            Math.Max(0, Math.Round(prediction.ForecastedSales[i], 2)),
            Math.Max(0, Math.Round(prediction.LowerBound[i], 2)),
            Math.Max(0, Math.Round(prediction.UpperBound[i], 2)))).ToArray();
        return new ForecastResponse(
            _history.Select(x => new SalesPoint(x.Month.ToString("yyyy-MM"), x.Sales)).ToArray(),
            forecast,
            "ML.NET SSA time-series forecast; confidence bounds are estimates, not guarantees.");
    }
}

public sealed record HistoryPoint(DateOnly Month, float Sales);
public sealed class SalesData { public float Sales { get; set; } }
public sealed class ForecastOutput
{
    [VectorType] public float[] ForecastedSales { get; set; } = [];
    [VectorType] public float[] LowerBound { get; set; } = [];
    [VectorType] public float[] UpperBound { get; set; } = [];
}
public sealed record SalesPoint(string Month, float Sales);
public sealed record ForecastPoint(string Month, double Sales, double LowerBound, double UpperBound);
public sealed record ForecastResponse(SalesPoint[] History, ForecastPoint[] Forecast, string Note);

using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using SalesForecasting.Poc.Data;
using SalesForecasting.Poc.Models;

namespace SalesForecasting.Poc.Services;

public sealed class SalesForecastService
{
    private readonly MLContext _ml = new(seed: 42);
    private readonly SalesRepository _repository;

    public SalesForecastService(SalesRepository repository) => _repository = repository;

    public ForecastResponse GetForecast(int horizon)
    {
        var history = _repository.GetAll();
        if (history.Length < 12)
            throw new ArgumentException("Enter at least 12 monthly sales records before forecasting.");
        for (var i = 1; i < history.Length; i++)
        {
            if (history[i].Month != history[i - 1].Month.AddMonths(1))
            {
                var missingMonth = history[i - 1].Month.AddMonths(1);
                throw new ArgumentException($"Monthly sales are missing for {missingMonth:yyyy-MM}. Add the missing months to continue the forecast.");
            }
        }

        var modelRows = history.Select(point => new SalesData { Sales = point.Sales });
        var view = _ml.Data.LoadFromEnumerable(modelRows);
        var pipeline = _ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(ForecastOutput.ForecastedSales),
            inputColumnName: nameof(SalesData.Sales),
            windowSize: 3,
            seriesLength: Math.Min(12, history.Length),
            trainSize: history.Length,
            horizon: horizon,
            confidenceLevel: 0.95f,
            confidenceLowerBoundColumn: nameof(ForecastOutput.LowerBound),
            confidenceUpperBoundColumn: nameof(ForecastOutput.UpperBound));
        var model = pipeline.Fit(view);
        var engine = model.CreateTimeSeriesEngine<SalesData, ForecastOutput>(_ml);
        var prediction = engine.Predict();
        var lastMonth = history[^1].Month;
        var forecast = Enumerable.Range(0, horizon).Select(i => new ForecastPoint(
            lastMonth.AddMonths(i + 1).ToString("yyyy-MM"),
            Math.Max(0, Math.Round(prediction.ForecastedSales[i], 2)),
            Math.Max(0, Math.Round(prediction.LowerBound[i], 2)),
            Math.Max(0, Math.Round(prediction.UpperBound[i], 2)))).ToArray();

        return new ForecastResponse(
            history.Select(x => new SalesPoint(x.Month.ToString("yyyy-MM"), x.Sales)).ToArray(),
            forecast,
            "ML.NET SSA time-series forecast; confidence bounds are estimates, not guarantees.");
    }
}

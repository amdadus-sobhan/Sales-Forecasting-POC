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

        var prediction = Predict(history, horizon);
        var lastMonth = history[^1].Month;
        var forecast = Enumerable.Range(0, horizon).Select(i => new ForecastPoint(
            lastMonth.AddMonths(i + 1).ToString("yyyy-MM"),
            Math.Max(0, Math.Round(prediction.ForecastedSales[i], 2)),
            Math.Max(0, Math.Round(prediction.LowerBound[i], 2)),
            Math.Max(0, Math.Round(prediction.UpperBound[i], 2)))).ToArray();

        return new ForecastResponse(
            history.Select(x => new SalesPoint(x.Month.ToString("yyyy-MM"), x.Sales)).ToArray(),
            forecast,
            Backtest(history),
            "ML.NET SSA time-series forecast; confidence bounds are estimates, not guarantees.");
    }

    private ForecastOutput Predict(HistoryPoint[] training, int horizon)
    {
        var view = _ml.Data.LoadFromEnumerable(training.Select(point => new SalesData { Sales = point.Sales }));
        var pipeline = _ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(ForecastOutput.ForecastedSales),
            inputColumnName: nameof(SalesData.Sales),
            windowSize: 3,
            seriesLength: Math.Min(12, training.Length),
            trainSize: training.Length,
            horizon: horizon,
            confidenceLevel: 0.95f,
            confidenceLowerBoundColumn: nameof(ForecastOutput.LowerBound),
            confidenceUpperBoundColumn: nameof(ForecastOutput.UpperBound));
        return pipeline.Fit(view).CreateTimeSeriesEngine<SalesData, ForecastOutput>(_ml).Predict();
    }

    private BacktestReport? Backtest(HistoryPoint[] history)
    {
        // Keep the final six months out of training and compare them with a single
        // multi-step forecast made only from earlier records.
        var monthsToEvaluate = Math.Min(6, history.Length - 12);
        if (monthsToEvaluate < 1)
            return null;

        var training = history[..^monthsToEvaluate];
        var actuals = history[^monthsToEvaluate..];
        var prediction = Predict(training, monthsToEvaluate);
        var points = actuals.Select((actual, index) =>
        {
            var forecast = Math.Max(0, prediction.ForecastedSales[index]);
            return new BacktestPoint(
                actual.Month.ToString("yyyy-MM"),
                Math.Round(actual.Sales, 2),
                Math.Round(forecast, 2),
                Math.Round(Math.Abs(actual.Sales - forecast), 2));
        }).ToArray();

        var actualTotal = points.Sum(point => point.Actual);
        var mae = points.Average(point => point.AbsoluteError);
        var wape = actualTotal == 0 ? 0 : points.Sum(point => point.AbsoluteError) / actualTotal * 100;
        return new BacktestReport(
            points.Length,
            Math.Round(mae, 2),
            Math.Round(wape, 2),
            points,
            "Backtest: the model was trained on earlier months only, then compared with the following actual months. This is a small holdout sample, so results can vary as more data is added.");
    }
}

using Microsoft.ML.Data;

namespace SalesForecasting.Poc.Models;

public sealed record HistoryPoint(DateOnly Month, float Sales);
public sealed record SalesEntryRequest(string Month, double Sales);
public sealed record SalesUpdateRequest(double Sales);
public sealed record SalesPoint(string Month, float Sales);
public sealed record ForecastPoint(string Month, double Sales, double LowerBound, double UpperBound);
public sealed record ForecastResponse(SalesPoint[] History, ForecastPoint[] Forecast, string Note);

public sealed class SalesData
{
    public float Sales { get; set; }
}

public sealed class ForecastOutput
{
    [VectorType] public float[] ForecastedSales { get; set; } = [];
    [VectorType] public float[] LowerBound { get; set; } = [];
    [VectorType] public float[] UpperBound { get; set; } = [];
}

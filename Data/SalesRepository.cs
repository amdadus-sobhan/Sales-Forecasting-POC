using System.Globalization;
using Microsoft.Data.Sqlite;
using SalesForecasting.Poc.Models;

namespace SalesForecasting.Poc.Data;

public sealed class SalesRepository
{
    private readonly string _connectionString;

    public SalesRepository(string databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS MonthlySales (
                Month TEXT PRIMARY KEY,
                Sales REAL NOT NULL CHECK (Sales >= 0)
            );
            """;
        command.ExecuteNonQuery();
    }

    public HistoryPoint[] GetAll()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Month, Sales FROM MonthlySales ORDER BY Month;";
        using var reader = command.ExecuteReader();
        var rows = new List<HistoryPoint>();
        while (reader.Read())
        {
            rows.Add(new HistoryPoint(
                DateOnly.ParseExact(reader.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                (float)reader.GetDouble(1)));
        }
        return rows.ToArray();
    }

    public void Upsert(HistoryPoint point)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO MonthlySales (Month, Sales) VALUES ($month, $sales)
            ON CONFLICT(Month) DO UPDATE SET Sales = excluded.Sales;
            """;
        command.Parameters.AddWithValue("$month", point.Month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$sales", point.Sales);
        command.ExecuteNonQuery();
    }

    public void Delete(DateOnly month)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MonthlySales WHERE Month = $month;";
        command.Parameters.AddWithValue("$month", month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }

    public void Clear()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MonthlySales;";
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}

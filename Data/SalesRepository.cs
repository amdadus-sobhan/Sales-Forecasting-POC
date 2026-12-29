using System.Globalization;
using Microsoft.Data.Sqlite;
using SalesForecasting.Poc.Models;

namespace SalesForecasting.Poc.Data;

public sealed class SalesRepository
{
    private readonly string _connectionString;

    public SalesRepository(string databasePath, string sampleDataPath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS MonthlySales (
                Month TEXT PRIMARY KEY,
                Sales REAL NOT NULL CHECK (Sales >= 0)
            );
            CREATE TABLE IF NOT EXISTS AppMetadata (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
        SeedFromCsvOnce(sampleDataPath);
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

    public bool UpdateSales(DateOnly month, float sales)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE MonthlySales SET Sales = $sales WHERE Month = $month;";
        command.Parameters.AddWithValue("$month", month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$sales", sales);
        return command.ExecuteNonQuery() > 0;
    }

    public void Delete(DateOnly month)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MonthlySales WHERE Month = $month;";
        command.Parameters.AddWithValue("$month", month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void SeedFromCsvOnce(string sampleDataPath)
    {
        if (!File.Exists(sampleDataPath))
            return;

        using var connection = Open();
        using var checkCommand = connection.CreateCommand();
        checkCommand.CommandText = "SELECT Value FROM AppMetadata WHERE Key = 'SampleDataV1';";
        if (checkCommand.ExecuteScalar() is not null)
            return;

        using var transaction = connection.BeginTransaction();
        foreach (var line in File.ReadLines(sampleDataPath).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 ||
                !DateOnly.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var month) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var sales) ||
                !float.IsFinite(sales) || sales < 0)
                throw new InvalidDataException($"Invalid sample sales CSV row: '{line}'.");

            using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText = "INSERT OR IGNORE INTO MonthlySales (Month, Sales) VALUES ($month, $sales);";
            insertCommand.Parameters.AddWithValue("$month", month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            insertCommand.Parameters.AddWithValue("$sales", sales);
            insertCommand.ExecuteNonQuery();
        }
        using var markerCommand = connection.CreateCommand();
        markerCommand.Transaction = transaction;
        markerCommand.CommandText = "INSERT INTO AppMetadata (Key, Value) VALUES ('SampleDataV1', 'Loaded');";
        markerCommand.ExecuteNonQuery();
        transaction.Commit();
    }
}

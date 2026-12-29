# Sales Forecasting POC (.NET + ML.NET)

A small ASP.NET Core app with a SQLite database for monthly sales entry and an ML.NET SSA forecast dashboard.

## Run locally

Requires the .NET 9 SDK.

```powershell
dotnet restore
dotnet run
```

Open the URL printed by `dotnet run` (the included Visual Studio profile uses `http://localhost:8080`).

## Enter sales data

Use the **Monthly sales data** form to save a month and its sales amount. Saving a month that already exists updates that month's value. Entries are stored in `Data/sales-forecast.db`; use the row Delete action or Clear all records to remove data.

Forecasting requires at least 12 consecutive monthly records with no gaps. Choose a 3, 6, or 12 month horizon. The app shows sample-free state until you enter enough history.

The database is ignored by Git so sales data is not committed to the repository. Keep client data out of public repositories. This local SQLite setup is for the POC; a hosted deployment needs persistent storage or a managed database so saved entries survive restarts and redeploys.

## Project layout

- `Program.cs` — app setup and dependency registration
- `Endpoints/` — HTTP API routes
- `Data/` — SQLite repository
- `Services/` — ML.NET forecasting service
- `Models/` — input and response types
- `wwwroot/` — browser dashboard

## Forecast notes

The model uses ML.NET SSA. The forecast and confidence bounds are estimates, not guarantees. For a meaningful evaluation, compare against held-out historical months and a simple baseline before using forecasts for decisions.

## Docker

The included `Dockerfile` builds the app. The SQLite file is written inside the container's `Data` directory, so configure persistent storage or use a managed database when hosting it.

# Sales Forecasting POC (.NET + ML.NET)

A small ASP.NET Core app with a SQLite database for monthly sales entry and an ML.NET SSA forecast dashboard.

## Run locally

Requires the .NET 10 SDK.

```powershell
dotnet restore
dotnet run
```

Open the URL printed by `dotnet run` (the included Visual Studio profile uses `http://localhost:8080`).

## Enter sales data

The landing page (`/`) is the forecast dashboard. It shows the last 12, 24, or 60 months on the chart while the model uses all saved history. Use **Manage sales data** to open `/data.html`, where you can add, update, and delete monthly entries. New months are added while existing months remain. Saving a month that already exists updates that month's value. Entries are stored in `Data/sales-forecast.db`.

On first launch, the app adds the 24 fictional months in `Data/monthly-sales.csv` to the database. Existing months are never replaced during seeding; missing sample months are added only once. The seed marker prevents sample rows from being re-added after a user deletes one.

Forecasting requires at least 12 consecutive monthly records with no gaps. Use the dashboard range slider to choose a forecast horizon from 1 to 12 months.

The database is ignored by Git so sales data is not committed to the repository. Keep client data out of public repositories. In Production, the app stores SQLite under `$HOME/sales-data` by default; set `SALES_DATA_DIRECTORY` to override it. On Azure App Service, `$HOME` maps to persistent app storage.

## Publish for a client demo

In Visual Studio, right-click the project and choose **Publish** → **Azure** → **Azure App Service**. Create a Web App with the **.NET 10** runtime and **Free (F1)** plan, then publish. The app uses the App Service home directory for SQLite so entries survive app restarts. F1 is for demo/testing use and has limited shared CPU; it has no production SLA.

For a Render free Docker demo, the app can run from the included `Dockerfile`, but Render's free filesystem is ephemeral. SQLite entries can disappear after idle spin-down, restart, or redeploy, so don't use that option when the client needs saved data to persist.

## Project layout

- `Program.cs` — app setup and dependency registration
- `Endpoints/` — HTTP API routes
- `Data/` — SQLite repository
- `Services/` — ML.NET forecasting service
- `Models/` — input and response types
- `wwwroot/index.html` — landing page forecast dashboard
- `wwwroot/data.html` — separate sales entry and delete page

## Forecast notes

The model uses ML.NET SSA. The forecast and confidence bounds are estimates, not guarantees. For a meaningful evaluation, compare against held-out historical months and a simple baseline before using forecasts for decisions.

## Docker

The included `Dockerfile` builds the app. The SQLite file is written inside the container's `Data` directory, so configure persistent storage or use a managed database when hosting it.

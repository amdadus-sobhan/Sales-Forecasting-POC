# Sales Forecasting POC (.NET + ML.NET)

A small ASP.NET Core app that trains an ML.NET SSA time-series model from monthly sales and shows a 3, 6, or 12 month forecast in a browser. It uses sample data only.

## Run locally

Requires the .NET 9 SDK.

```powershell
dotnet restore
dotnet run
```

Open the URL printed by `dotnet run` (usually `http://localhost:5000` or `http://localhost:5xxx`). The JSON endpoint is `/api/forecast?horizon=6`; `/api/health` is a simple health check.

## Data format

Replace `Data/monthly-sales.csv` with two columns: `Month,Sales`. Dates should be monthly and use `yyyy-MM-dd`; sales must be numeric. Keep at least 12 rows. The included values are fictional demo data.

## Model notes

The app trains an SSA (Singular Spectrum Analysis) forecasting model from the CSV when it starts serving a forecast. Forecasts are estimates; this dataset is intentionally small and only demonstrates the workflow. For a meaningful evaluation, use the client's historical data, hold out later months, and compare forecast errors against a simple baseline before presenting it as decision support.

## Deploy as a free POC

The included `Dockerfile` can be used with a container host such as Render. Create a **Web Service** from the GitHub repository, select Docker, and use the free instance for a demo. Free services can sleep while idle, so open the app shortly before a meeting. A host may change its free tier or limits; confirm current terms in its dashboard.

The app listens on the port supplied by `PORT` in a container. The sample CSV is bundled with the app, so no hosted database is needed.

## GitHub

Create an empty GitHub repository, then from this folder run:

```powershell
git init
git add .
git commit -m "Add ML.NET sales forecasting POC"
git branch -M main
git remote add origin https://github.com/OWNER/REPOSITORY.git
git push -u origin main
```

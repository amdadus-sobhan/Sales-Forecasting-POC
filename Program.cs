using SalesForecasting.Poc.Data;
using SalesForecasting.Poc.Endpoints;
using SalesForecasting.Poc.Services;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var sampleDataPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "monthly-sales.csv");
var configuredDataDirectory = Environment.GetEnvironmentVariable("SALES_DATA_DIRECTORY");
var homeDirectory = Environment.GetEnvironmentVariable("HOME");
var dataDirectory = !string.IsNullOrWhiteSpace(configuredDataDirectory)
    ? configuredDataDirectory
    : builder.Environment.IsProduction() && !string.IsNullOrWhiteSpace(homeDirectory)
        ? Path.Combine(homeDirectory, "sales-data")
        : Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDirectory);
var databasePath = Path.Combine(dataDirectory, "sales-forecast.db");
builder.Services.AddSingleton(new SalesRepository(databasePath, sampleDataPath));
builder.Services.AddSingleton<SalesForecastService>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapSalesEndpoints();
app.Run();

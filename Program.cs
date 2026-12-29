using SalesForecasting.Poc.Data;
using SalesForecasting.Poc.Endpoints;
using SalesForecasting.Poc.Services;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDirectory);
var databasePath = Path.Combine(dataDirectory, "sales-forecast.db");
var sampleDataPath = Path.Combine(dataDirectory, "monthly-sales.csv");
builder.Services.AddSingleton(new SalesRepository(databasePath, sampleDataPath));
builder.Services.AddSingleton<SalesForecastService>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapSalesEndpoints();
app.Run();

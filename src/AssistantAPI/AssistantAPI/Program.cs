using AssistantAPI.Api.Endpoints;
using AssistantAPI.Application.Services;
using AssistantAPI.Application.Validators;
using AssistantAPI.Domain.Interfaces;
using AssistantAPI.Infrastructure.Cache;
using AssistantAPI.Infrastructure.Data;
using AssistantAPI.Infrastructure.Data.Repositories;
using AssistantAPI.Infrastructure.ExternalApis;
using AssistantAPI.Infrastructure.ExternalApis.AlphaVantage;
using AssistantAPI.Infrastructure.ExternalApis.AwesomeApi;
using AssistantAPI.Infrastructure.ExternalApis.Binance;
using AssistantAPI.Infrastructure.ExternalApis.CoinGecko;
using AssistantAPI.Infrastructure.ExternalApis.OpenMeteo;
using AssistantAPI.Infrastructure.ExternalApis.OpenWeatherMap;
using AssistantAPI.Infrastructure.Jobs;
using AssistantAPI.Infrastructure.Messaging.Publishers;
using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Polly;
using Serilog;
using StackExchange.Redis;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

var configuration = builder.Configuration;
var postgresConnection = configuration.GetConnectionString("Postgres");

// Infrastructure that needs live brokers/DB (RabbitMQ, Hangfire, migrations) is
// skipped under the "Testing" environment so integration tests can boot the app
// with an in-memory database and no external services.
var isTesting = builder.Environment.IsEnvironment("Testing");

// Database
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(postgresConnection));

// Redis cache (fail-soft: abortConnect=false keeps startup working if Redis is down)
var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect($"{redisConnection},abortConnect=false"));
builder.Services.AddSingleton<ICacheService, RedisCacheService>();

// External API configuration
builder.Services.Configure<ExternalApisOptions>(
    configuration.GetSection(ExternalApisOptions.SectionName));
var externalApis = configuration.GetSection(ExternalApisOptions.SectionName).Get<ExternalApisOptions>()
    ?? new ExternalApisOptions();

// Transient HTTP error policy (3 retries with a 2s back-off)
IAsyncPolicy<HttpResponseMessage> RetryPolicy() =>
    Policy<HttpResponseMessage>
        .Handle<HttpRequestException>()
        .OrResult(r => (int)r.StatusCode >= 500)
        .WaitAndRetryAsync(3, _ => TimeSpan.FromSeconds(2));

builder.Services.AddHttpClient<IBinanceClient, BinanceClient>(c =>
    c.BaseAddress = new Uri(externalApis.Binance)).AddPolicyHandler(RetryPolicy());
builder.Services.AddHttpClient<IAwesomeApiClient, AwesomeApiClient>(c =>
    c.BaseAddress = new Uri(externalApis.AwesomeApi)).AddPolicyHandler(RetryPolicy());
builder.Services.AddHttpClient<ICoinGeckoClient, CoinGeckoClient>(c =>
    c.BaseAddress = new Uri(externalApis.CoinGecko)).AddPolicyHandler(RetryPolicy());
builder.Services.AddHttpClient<IAlphaVantageClient, AlphaVantageClient>(c =>
    c.BaseAddress = new Uri(externalApis.AlphaVantage)).AddPolicyHandler(RetryPolicy());
builder.Services.AddHttpClient<IOpenMeteoClient, OpenMeteoClient>(c =>
    c.BaseAddress = new Uri(externalApis.OpenMeteo)).AddPolicyHandler(RetryPolicy());
builder.Services.AddHttpClient<IOpenWeatherMapClient, OpenWeatherMapClient>(c =>
    c.BaseAddress = new Uri(externalApis.OpenWeatherMap)).AddPolicyHandler(RetryPolicy());

// DI
builder.Services.AddScoped<IBillRepository, BillRepository>();
builder.Services.AddScoped<IBillService, BillService>();
builder.Services.AddScoped<IAlertRepository, AlertRepository>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IAlertPublisher, AlertPublisher>();
builder.Services.AddScoped<IMarketAggregatorService, MarketAggregatorService>();
builder.Services.AddScoped<IWeatherAggregatorService, WeatherAggregatorService>();
builder.Services.AddScoped<IPolymarketRepository, PolymarketRepository>();
builder.Services.AddScoped<IPolymarketService, PolymarketService>();
builder.Services.AddScoped<MarketRefreshJob>();
builder.Services.AddScoped<AlertDispatcherJob>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateBillRequestValidator>();

if (!isTesting)
{
    // MassTransit + RabbitMQ — publishes alert notifications consumed by the Python bot
    builder.Services.AddMassTransit(x =>
    {
        x.UsingRabbitMq((_, cfg) =>
        {
            cfg.Host(
                configuration["RabbitMQ:Host"] ?? "localhost",
                h =>
                {
                    h.Username(configuration["RabbitMQ:User"] ?? "guest");
                    h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                });
        });
    });

    // Hangfire (Postgres-backed scheduler)
    builder.Services.AddHangfire(cfg => cfg
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(postgresConnection)));
    builder.Services.AddHangfireServer();
}

var app = builder.Build();

app.UseExceptionHandler("/error");
app.Map("/error", () => Results.Problem());

app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));
app.MapBillEndpoints();
app.MapMarketEndpoints();
app.MapWeatherEndpoints();
app.MapAlertEndpoints();
app.MapPolymarketEndpoints();

if (!isTesting)
{
    app.UseHangfireDashboard("/hangfire");

    // Auto-migrate on startup (dev only — use proper migration strategy in prod)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }

    // Recurring jobs
    RecurringJob.AddOrUpdate<MarketRefreshJob>("market-refresh", j => j.ExecuteAsync(), "*/1 * * * *");
    RecurringJob.AddOrUpdate<AlertDispatcherJob>("alert-dispatcher", j => j.ExecuteAsync(), "*/30 * * * * *");
}

app.Run();

// Exposed for WebApplicationFactory in integration tests.
public partial class Program { }

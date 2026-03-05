using IpaMonitoring.Api.Endpoints;
using IpaMonitoring.BuildingBlocks.Infrastructure.DependencyInjection;
using IpaMonitoring.Modules.Ipam.Infrastructure.DependencyInjection;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddBuildingBlocksInfrastructure();
builder.Services.AddIpamInfrastructure(builder.Configuration);
builder.Services.AddLogAnalyticsInfrastructure(builder.Configuration, addQueueConsumer: false);

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => Results.Redirect("/api/v1/system/info"));

app.MapGet("/api/v1/system/info", () =>
{
    return Results.Ok(new
    {
        service = "IpaMonitoring.Api",
        templateVersion = "0.3.0",
        architecture = "Modular Monolith + PostgreSQL + ClickHouse + RabbitMQ + Redis",
        utcNow = DateTimeOffset.UtcNow
    });
});

app.MapGet("/api/v1/health", () => Results.Ok(new { status = "healthy" }));

app.MapIpamEndpoints();
app.MapLogAnalyticsEndpoints();

app.Run();

public partial class Program;

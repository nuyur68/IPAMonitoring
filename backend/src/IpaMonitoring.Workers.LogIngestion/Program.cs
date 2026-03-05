using IpaMonitoring.BuildingBlocks.Infrastructure.DependencyInjection;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.DependencyInjection;
using IpaMonitoring.Workers.LogIngestion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddBuildingBlocksInfrastructure();
builder.Services.AddLogAnalyticsInfrastructure(builder.Configuration, addQueueConsumer: true);
builder.Services.Configure<LogIngestionWorkerOptions>(
    builder.Configuration.GetSection(LogIngestionWorkerOptions.SectionName));
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();

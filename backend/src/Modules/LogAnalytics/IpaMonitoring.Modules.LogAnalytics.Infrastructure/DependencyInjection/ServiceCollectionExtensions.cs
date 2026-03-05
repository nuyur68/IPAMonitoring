using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.HostedServices;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Queues;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Storage;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLogAnalyticsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool addQueueConsumer)
    {
        services.Configure<LogIngestionQueueOptions>(configuration.GetSection(LogIngestionQueueOptions.SectionName));

        var clickHouseConnectionString = configuration.GetConnectionString("LogsClickHouse")
            ?? throw new InvalidOperationException("Connection string 'LogsClickHouse' is not configured.");

        services.TryAddSingleton(_ => ClickHouseConnectionOptions.Parse(clickHouseConnectionString));

        services.AddHttpClient<ClickHouseLogsClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<ClickHouseConnectionOptions>();
            httpClient.BaseAddress = new Uri($"http://{options.Host}:{options.Port}/");
            httpClient.Timeout = TimeSpan.FromSeconds(15);
        });

        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IDistributedCache)))
        {
            var redisConnectionString = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Connection string 'Redis' is not configured.");

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "ipamonitoring:logs:";
            });
        }

        services.TryAddSingleton<ILogIngestionService, LogIngestionService>();
        services.TryAddSingleton<ILogQueryService, LogQueryService>();
        services.TryAddSingleton<ILogIngestionQueue, RabbitMqLogIngestionQueue>();

        if (addQueueConsumer)
        {
            services.AddHostedService<QueuedLogIngestionBackgroundService>();
        }

        return services;
    }
}

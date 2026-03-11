using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using IpaMonitoring.Modules.Ipam.Infrastructure.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace IpaMonitoring.Modules.Ipam.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIpamInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var postgresConnectionString = configuration.GetConnectionString("IpamPostgres")
            ?? throw new InvalidOperationException("Connection string 'IpamPostgres' is not configured.");

        services.TryAddSingleton(_ => NpgsqlDataSource.Create(postgresConnectionString));

        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IDistributedCache)))
        {
            var redisConnectionString = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Connection string 'Redis' is not configured.");

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "ipamonitoring:ipam:";
            });
        }

        services.TryAddSingleton<IIpamReadService, PostgresIpamReadService>();
        services.TryAddSingleton<IIpamWriteService, PostgresIpamWriteService>();

        return services;
    }
}

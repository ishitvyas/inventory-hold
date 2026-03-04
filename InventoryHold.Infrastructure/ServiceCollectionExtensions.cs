using InventoryHold.Domain.Repositories;
using InventoryHold.Infrastructure.Caching;
using InventoryHold.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInventoryHoldInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MongoOptions>(configuration.GetSection(MongoOptions.SectionName));
        var mongoOptions = configuration.GetSection(MongoOptions.SectionName).Get<MongoOptions>();
        if (!string.IsNullOrEmpty(mongoOptions?.ConnectionString))
        {
            var connectionString = mongoOptions.ConnectionString;
            var databaseName = mongoOptions.DatabaseName ?? "InventoryHold";
            services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
            services.AddSingleton(sp =>
            {
                var client = sp.GetRequiredService<IMongoClient>();
                return client.GetDatabase(databaseName);
            });
            services.AddSingleton<MongoHoldRepository>();
            services.AddSingleton<MongoInventoryRepository>();
        }

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "InventoryHold:";
            });
        }

        if (!string.IsNullOrEmpty(mongoOptions?.ConnectionString) && !string.IsNullOrEmpty(redisConnection))
        {
            services.AddSingleton<IHoldRepository>(sp =>
                new CachedHoldRepository(
                    sp.GetRequiredService<MongoHoldRepository>(),
                    sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(),
                    sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CachedHoldRepository>>()));
            services.AddSingleton<IInventoryRepository>(sp =>
                new CachedInventoryRepository(
                    sp.GetRequiredService<MongoInventoryRepository>(),
                    sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(),
                    sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CachedInventoryRepository>>()));
        }
        else if (!string.IsNullOrEmpty(mongoOptions?.ConnectionString))
        {
            services.AddSingleton<IHoldRepository>(sp => sp.GetRequiredService<MongoHoldRepository>());
            services.AddSingleton<IInventoryRepository>(sp => sp.GetRequiredService<MongoInventoryRepository>());
        }

        return services;
    }
}

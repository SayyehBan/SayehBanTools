using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using SayehBanTools.Service.Redis.Interface;
using SayehBanTools.Service.Redis.Repository;
using SayehBanTools.Utilities.Helper;
using StackExchange.Redis;
using System.Data;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// مدل تنظیمات Redis قابل استفاده در تمام میکروسرویس‌ها
/// </summary>
public sealed class SayehBanRedisConfig
{
    public string? ServerUrl { get; set; }
    public string? InstanceName { get; set; }
}

/// <summary>
/// افزونه پیکربندی یکپارچه Redis، IConnectionMultiplexer، IMemoryCache و ICache
/// </summary>
public static class RedisExtensions
{
    /// <summary>
    /// ثبت یکپارچه Redis از SQL Server (RedisConfigGet) همراه با IConnectionMultiplexer، IMemoryCache و ICache
    /// </summary>
    public static IServiceCollection AddSayehBanRedisFromSql(
        this IServiceCollection services,
        Func<IServiceProvider, Task<string>> connectionStringLoader,
        string storedProcedure = "[dbo].[RedisConfigGet]",
        bool registerMultiplexer = true,
        bool registerICache = true)
    {
        ArgumentNullException.ThrowIfNull(connectionStringLoader);

        return services.AddSayehBanRedis(async sp =>
        {
            var cs = await connectionStringLoader(sp);
            await using var conn = new SqlConnection(cs);
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<SayehBanRedisConfig>(storedProcedure, commandType: CommandType.StoredProcedure);
        }, registerMultiplexer, registerICache);
    }

    /// <summary>
    /// ثبت یکپارچه Redis با delegate سفارشی، تطبیق خودکار آدرس Docker/Localhost، ثبت Multiplexer و ICache
    /// </summary>
    public static IServiceCollection AddSayehBanRedis(
        this IServiceCollection services,
        Func<IServiceProvider, Task<SayehBanRedisConfig?>> configLoader,
        bool registerMultiplexer = true,
        bool registerICache = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configLoader);

        SayehBanRedisConfig ResolveConfig(IServiceProvider sp)
        {
            using var scope = sp.CreateScope();
            var cfg = configLoader(scope.ServiceProvider).GetAwaiter().GetResult();
            if (cfg == null || string.IsNullOrWhiteSpace(cfg.ServerUrl))
                throw new InvalidOperationException("Redis configuration or ServerUrl is missing or invalid.");
            return cfg;
        }

        ConfigurationOptions BuildOptions(SayehBanRedisConfig cfg)
        {
            var resolvedServerUrl = RuntimeEnvironmentHelper.ResolveServiceHost(cfg.ServerUrl!);
            return new ConfigurationOptions
            {
                EndPoints = { resolvedServerUrl },
                AbortOnConnectFail = false,
                ConnectTimeout = 5000,
                SyncTimeout = 5000,
                AllowAdmin = false
            };
        }

        services.AddStackExchangeRedisCache(options =>
        {
            using var tempProvider = services.BuildServiceProvider();
            var cfg = ResolveConfig(tempProvider);
            if (!string.IsNullOrWhiteSpace(cfg.InstanceName))
            {
                options.InstanceName = cfg.InstanceName;
            }
            options.ConfigurationOptions = BuildOptions(cfg);
        });

        if (registerMultiplexer)
        {
            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                var cfg = ResolveConfig(sp);
                return ConnectionMultiplexer.Connect(BuildOptions(cfg));
            });
        }

        if (registerICache)
        {
            services.AddMemoryCache();
            services.AddScoped<ICache>(sp =>
            {
                var distributedCache = sp.GetService<IDistributedCache>();
                var memoryCache = sp.GetRequiredService<IMemoryCache>();
                var redisConnection = sp.GetService<IConnectionMultiplexer>();
                return new RCache(distributedCache, memoryCache, redisConnection, useDistributedCache: true);
            });
        }

        return services;
    }
}

using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System.Data;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// افزونه CORS با پشتیبانی از خواندن دامنه‌های مجاز از SQL Server یا منبع سفارشی
/// </summary>
public static class AddCorsExtention
{
    /// <summary>
    /// لیست دامنه‌های پیش‌فرض محیط توسعه و سرویس‌های سایه‌بان
    /// </summary>
    public static readonly string[] DefaultAllowedOrigins =
    {
        "http://localhost:3000",
        "http://localhost:5173",
        "http://localhost:5174",
        "http://localhost:8095",
        "http://localhost:8096",
        "http://localhost:8097",
        "http://localhost:8098"
    };

    /// <summary>
    /// پیکربندی CORS با خواندن مستقیم دامنه‌های مجاز از SQL Server (Cors_Get)
    /// </summary>
    public static Task<IServiceCollection> AddSayehBanCorsFromSqlAsync(
        this IServiceCollection services,
        Func<IServiceProvider, Task<string>> connectionStringLoader,
        string storedProcedure = "[dbo].[Cors_Get]",
        string policyName = "ClientPermission",
        IEnumerable<string>? defaultOrigins = null)
    {
        ArgumentNullException.ThrowIfNull(connectionStringLoader);

        return services.AddSayehBanCorsAsync(async sp =>
        {
            var cs = await connectionStringLoader(sp);
            await using var conn = new SqlConnection(cs);
            await conn.OpenAsync();
            var rows = await conn.QueryAsync<CorsOriginRow>(storedProcedure, commandType: CommandType.StoredProcedure);
            return rows.Select(r => r.Url);
        }, policyName, defaultOrigins);
    }

    /// <summary>
    /// پیکربندی CORS با خواندن دامنه‌های مجاز از یک delegate سفارشی و ترکیب با دامنه‌های پیش‌فرض
    /// </summary>
    public static async Task<IServiceCollection> AddSayehBanCorsAsync(
        this IServiceCollection services,
        Func<IServiceProvider, Task<IEnumerable<string>>> originsLoader,
        string policyName = "ClientPermission",
        IEnumerable<string>? defaultOrigins = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(originsLoader);

        var defaults = (defaultOrigins ?? DefaultAllowedOrigins).ToArray();
        var corsUrls = defaults;

        try
        {
            await using var tempProvider = services.BuildServiceProvider();
            using var scope = tempProvider.CreateScope();
            var loaded = (await originsLoader(scope.ServiceProvider))
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim().TrimEnd('/'))
                .ToList();

            if (loaded.Count > 0)
            {
                corsUrls = loaded
                    .Concat(defaults)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not load CORS origins from database; using fallback defaults.");
        }

        services.AddCors(options =>
        {
            options.AddPolicy(policyName, policy =>
            {
                policy.AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithOrigins(corsUrls)
                    .AllowCredentials();
            });
        });

        return services;
    }

    private sealed class CorsOriginRow
    {
        public int CorsID { get; set; }
        public string Url { get; set; } = string.Empty;
    }
}

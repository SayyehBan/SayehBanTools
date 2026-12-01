using Dapper;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using SayehBanTools.Utilities.Helper;
using Serilog;
using System.Data;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// مدل تنظیمات Elasticsearch قابل استفاده در تمام میکروسرویس‌ها
/// </summary>
public sealed class SayehBanElasticsearchConfig
{
    public string? ServerUrl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool EnableDebugMode { get; set; }
    public bool DisableCertificateValidation { get; set; } = true;
}

/// <summary>
/// افزونه پیکربندی یکپارچه Elasticsearch از SQL Server یا delegate سفارشی
/// </summary>
public static class ElasticsearchExtensions
{
    /// <summary>
    /// ثبت ElasticsearchClient از SQL Server (ElasticsearchConfigGet)
    /// </summary>
    public static IServiceCollection AddSayehBanElasticsearchFromSql(
        this IServiceCollection services,
        Func<IServiceProvider, Task<string>> connectionStringLoader,
        string storedProcedure = "[dbo].[ElasticsearchConfigGet]",
        Action<ElasticsearchClientSettings>? configureSettings = null,
        bool enableHttpFallback = true,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        ArgumentNullException.ThrowIfNull(connectionStringLoader);

        return services.AddSayehBanElasticsearch(async sp =>
        {
            var cs = await connectionStringLoader(sp);
            await using var conn = new SqlConnection(cs);
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<SayehBanElasticsearchConfig>(storedProcedure, commandType: CommandType.StoredProcedure);
        }, configureSettings, enableHttpFallback, lifetime);
    }

    /// <summary>
    /// ثبت ElasticsearchClient با delegate سفارشی، تطبیق آدرس Docker/Localhost و پشتیبانی از HTTP fallback
    /// </summary>
    public static IServiceCollection AddSayehBanElasticsearch(
        this IServiceCollection services,
        Func<IServiceProvider, Task<SayehBanElasticsearchConfig?>> configLoader,
        Action<ElasticsearchClientSettings>? configureSettings = null,
        bool enableHttpFallback = true,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configLoader);

        ElasticsearchClient Factory(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var elasticConfig = configLoader(scope.ServiceProvider).GetAwaiter().GetResult();

            if (elasticConfig == null)
                throw new InvalidOperationException("Elasticsearch configuration is missing or invalid.");
            if (string.IsNullOrWhiteSpace(elasticConfig.ServerUrl))
                throw new InvalidOperationException("Elasticsearch ServerUrl is missing or invalid.");
            if (string.IsNullOrWhiteSpace(elasticConfig.Username) || string.IsNullOrWhiteSpace(elasticConfig.Password))
                throw new InvalidOperationException("Elasticsearch Username or Password is missing or invalid.");

            var resolvedUrl = RuntimeEnvironmentHelper.ResolveServiceUrl(elasticConfig.ServerUrl);
            var resolvedUri = new Uri(resolvedUrl);

            static bool IsInternalHost(Uri uri) =>
                uri.Host.Equals("es01", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("host.docker.internal", StringComparison.OrdinalIgnoreCase);

            ElasticsearchClient CreateClientForUri(Uri targetUri)
            {
                var s = new ElasticsearchClientSettings(targetUri)
                    .Authentication(new BasicAuthentication(elasticConfig.Username, elasticConfig.Password))
                    .ThrowExceptions();

                if (elasticConfig.DisableCertificateValidation || IsInternalHost(targetUri))
                    s.ServerCertificateValidationCallback(CertificateValidations.AllowAll);

                if (elasticConfig.EnableDebugMode)
                    s.EnableDebugMode();

                configureSettings?.Invoke(s);
                return new ElasticsearchClient(s);
            }

            var client = CreateClientForUri(resolvedUri);

            try
            {
                var pingResponse = client.PingAsync().GetAwaiter().GetResult();
                if (!pingResponse.ApiCallDetails.HasSuccessfulStatusCode)
                {
                    Log.Warning("Elasticsearch ping returned non-success status at {Url}: {DebugInfo}", resolvedUri, pingResponse.DebugInformation);
                }
                else
                {
                    Log.Information("Connected to Elasticsearch at {Url}", resolvedUri);
                }
            }
            catch (Exception ex) when (enableHttpFallback &&
                                       resolvedUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) &&
                                       IsInternalHost(resolvedUri))
            {
                var httpUri = new UriBuilder(resolvedUri) { Scheme = "http" }.Uri;
                try
                {
                    var httpClient = CreateClientForUri(httpUri);
                    var httpPing = httpClient.PingAsync().GetAwaiter().GetResult();
                    if (httpPing.ApiCallDetails.HasSuccessfulStatusCode)
                    {
                        Log.Warning("Elasticsearch HTTPS failed ({Error}); automatically switched to HTTP at {Url}", ex.Message, httpUri);
                        return httpClient;
                    }
                }
                catch
                {
                    // ignore fallback probe failure and log original error below
                }

                Log.Error(ex, "Exception during Elasticsearch initialization at {Url}: {Message}", resolvedUri, ex.Message);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Exception during Elasticsearch initialization at {Url}: {Message}", resolvedUri, ex.Message);
            }

            return client;
        }

        services.Add(new ServiceDescriptor(typeof(ElasticsearchClient), Factory, lifetime));
        return services;
    }
}

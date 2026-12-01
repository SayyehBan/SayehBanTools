using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Configuration;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// متدهای Extension برای ثبت و فعال‌سازی آسان خطاگیر و هشدارگیر سایه‌بان در تمام میکروسرویس‌ها
/// </summary>
public static class DiagnosticsClientExtensions
{
    /// <summary>
    /// ثبت سرویس‌های صف پس‌زمینه، اتصال SignalR به APIGateway، HttpClient و کاتالوگ کدهای خطای سرویس
    /// </summary>
    public static IServiceCollection AddSayehBanDiagnostics(
        this IServiceCollection services,
        IConfiguration configuration,
        string? serviceName = null,
        string? errorCodePrefix = null,
        Action<DiagnosticsClientOptions>? configure = null,
        IEnumerable<DiagnosticCodeSeedItem>? startupCodes = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHttpContextAccessor();

        var section = configuration.GetSection(DiagnosticsClientOptions.SectionName);
        services.Configure<DiagnosticsClientOptions>(section);

        services.PostConfigure<DiagnosticsClientOptions>(opts =>
        {
            if (!string.IsNullOrWhiteSpace(serviceName))
            {
                opts.ServiceName = serviceName.Trim();
                if (string.IsNullOrWhiteSpace(opts.ApplicationName))
                {
                    opts.ApplicationName = opts.ServiceName;
                }
            }
            if (!string.IsNullOrWhiteSpace(errorCodePrefix))
            {
                opts.ErrorCodePrefix = errorCodePrefix.Trim().ToUpperInvariant();
            }
            configure?.Invoke(opts);
        });

        services.AddHttpClient(DiagnosticsBackgroundDispatcher.HttpClientName, (sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<DiagnosticsClientOptions>>().Value;
            var baseUrl = DiagnosticsBackgroundDispatcher.ResolveGatewayBaseUrl(opts);
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.HttpTimeoutSeconds, 2, 30));
        });

        var seedList = startupCodes?.ToList();
        services.AddSingleton<DiagnosticsBackgroundDispatcher>(sp =>
            new DiagnosticsBackgroundDispatcher(
                sp.GetRequiredService<IHttpClientFactory>(),
                sp.GetRequiredService<IOptions<DiagnosticsClientOptions>>(),
                seedList));

        services.AddSingleton<IDiagnosticsReporter>(sp =>
            sp.GetRequiredService<DiagnosticsBackgroundDispatcher>());

        services.AddHostedService(sp =>
            sp.GetRequiredService<DiagnosticsBackgroundDispatcher>());

        services.AddSingleton<RemoteDiagnosticsSerilogSink>();

        return services;
    }

    /// <summary>
    /// ثبت رصدگر داخلی با پیاده‌سازی سفارشی IDiagnosticsReporter (مخصوص سرور مرکزی API_Diagnostics بدون ارسال حلقه‌ای HTTP)
    /// </summary>
    public static IServiceCollection AddSayehBanLocalDiagnostics<TReporter>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<DiagnosticsClientOptions>? configure = null)
        where TReporter : class, IDiagnosticsReporter
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHttpContextAccessor();

        var section = configuration.GetSection(DiagnosticsClientOptions.SectionName);
        services.Configure<DiagnosticsClientOptions>(section);
        if (configure is not null)
        {
            services.PostConfigure(configure);
        }

        services.AddSingleton<IDiagnosticsReporter>(sp =>
        {
            var reporter = ActivatorUtilities.CreateInstance<TReporter>(sp);
            var opts = sp.GetRequiredService<IOptions<DiagnosticsClientOptions>>().Value;
            PackageDiagnosticsBridge.RegisterReporter(reporter, opts);
            return reporter;
        });

        services.AddSingleton<RemoteDiagnosticsSerilogSink>();

        return services;
    }

    /// <summary>
    /// افزودن میدلور رصد خطاها، هشدارهای HTTP و کندی درخواست به پایپ‌لاین ASP.NET Core
    /// </summary>
    public static IApplicationBuilder UseSayehBanDiagnostics(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<DiagnosticsCaptureMiddleware>();
    }

    /// <summary>
    /// اتصال سینک Serilog به سرویس مرکزی API_Diagnostics از طریق DI
    /// </summary>
    public static LoggerConfiguration SayehBanDiagnostics(
        this LoggerSinkConfiguration sinkConfiguration,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(sinkConfiguration);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var sink = serviceProvider.GetService<RemoteDiagnosticsSerilogSink>();
        return sink is null ? sinkConfiguration.Sink(new NoOpSink()) : sinkConfiguration.Sink(sink);
    }

    private sealed class NoOpSink : Serilog.Core.ILogEventSink
    {
        public void Emit(Serilog.Events.LogEvent logEvent) { }
    }
}

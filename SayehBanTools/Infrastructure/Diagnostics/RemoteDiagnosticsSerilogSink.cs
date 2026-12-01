using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Serilog.Core;
using Serilog.Events;
using System.Text.Json;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// سینک اختصاصی Serilog برای ارسال خودکار خطاها و هشدارهای سرویس به API_Diagnostics
/// </summary>
public sealed class RemoteDiagnosticsSerilogSink : ILogEventSink
{
    private readonly IDiagnosticsReporter _reporter;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly DiagnosticsClientOptions _options;
    private readonly LogEventLevel _minimumLevel;

    /// <summary>سازنده سینک ریموت Serilog</summary>
    public RemoteDiagnosticsSerilogSink(
        IDiagnosticsReporter reporter,
        IOptions<DiagnosticsClientOptions> options,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _reporter = reporter ?? throw new ArgumentNullException(nameof(reporter));
        _options = options?.Value ?? new DiagnosticsClientOptions();
        _httpContextAccessor = httpContextAccessor;
        _minimumLevel = Enum.TryParse<LogEventLevel>(_options.MinimumSerilogLevel, true, out var parsed)
            ? parsed
            : LogEventLevel.Warning;
    }

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
    {
        if (!_options.Enabled || logEvent.Level < _minimumLevel) return;

        if (logEvent.Properties.TryGetValue("SkipDiagnosticsSink", out var skipVal) &&
            skipVal is ScalarValue { Value: true })
        {
            return;
        }

        var props = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in logEvent.Properties)
        {
            props[kv.Key] = Unwrap(kv.Value);
        }

        string? GetStr(string key) => props.TryGetValue(key, out var v) ? v?.ToString() : null;
        int? GetInt(string key) => props.TryGetValue(key, out var v) && int.TryParse(v?.ToString(), out var i) ? i : null;

        var sourceContext = GetStr("SourceContext");
        if (!string.IsNullOrEmpty(sourceContext) &&
            (sourceContext.Contains(DiagnosticsBackgroundDispatcher.HttpClientName, StringComparison.OrdinalIgnoreCase) ||
             sourceContext.StartsWith("Microsoft.AspNetCore.SignalR", StringComparison.OrdinalIgnoreCase) ||
             sourceContext.StartsWith("Microsoft.AspNetCore.Http.Connections", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var prefix = string.IsNullOrWhiteSpace(_options.ErrorCodePrefix) ? "APP" : _options.ErrorCodePrefix;
        var httpCtx = _httpContextAccessor?.HttpContext;
        var moduleName = GetStr("ModuleName") ?? httpCtx?.GetRouteValue("controller")?.ToString();
        var origin = DiagnosticOriginClassifier.Classify(
            logEvent.Exception,
            sourceContext,
            moduleName,
            GetStr("ErrorOrigin"),
            GetStr("PackageName"));

        props["ErrorOrigin"] = origin.ErrorOrigin;
        if (!string.IsNullOrWhiteSpace(origin.PackageName))
        {
            props["PackageName"] = origin.PackageName;
            props["PackageVersion"] = DiagnosticOriginClassifier.CurrentPackageVersion;
        }

        var errorCode = GetStr("ErrorCode");
        if (string.IsNullOrWhiteSpace(errorCode) && origin.IsPackageOrigin)
        {
            errorCode = logEvent.Exception is not null
                ? $"SBTOOLS_PKG_{logEvent.Exception.GetType().Name.ToUpperInvariant()}"
                : $"SBTOOLS_PKG_{logEvent.Level.ToString().ToUpperInvariant()}";
        }
        else if (string.IsNullOrWhiteSpace(errorCode) && logEvent.Exception is not null)
        {
            errorCode = $"{prefix}_{logEvent.Exception.GetType().Name.ToUpperInvariant()}";
        }
        else if (string.IsNullOrWhiteSpace(errorCode))
        {
            errorCode = $"{prefix}_SERILOG_{logEvent.Level.ToString().ToUpperInvariant()}";
        }

        var renderedMessage = logEvent.RenderMessage();
        if (origin.IsPackageOrigin && !string.IsNullOrWhiteSpace(origin.PackageName))
        {
            var pkgPrefix = $"[Package: {origin.PackageName}]";
            if (!renderedMessage.StartsWith(pkgPrefix, StringComparison.OrdinalIgnoreCase))
            {
                renderedMessage = $"{pkgPrefix} {renderedMessage}";
            }
        }

        var item = new SerilogIngestCaptureItem
        {
            Level = logEvent.Level.ToString(),
            ServiceName = GetStr("ServiceName") ?? _options.ServiceName,
            ErrorCode = errorCode,
            MessageTemplate = logEvent.MessageTemplate.Text,
            Message = renderedMessage,
            Exception = logEvent.Exception?.ToString(),
            SourceContext = origin.IsPackageOrigin ? (origin.DetectedModuleName ?? origin.PackageName ?? sourceContext) : sourceContext,
            RequestPath = GetStr("RequestPath") ?? httpCtx?.Request.Path.Value,
            HttpMethod = GetStr("HttpMethod") ?? httpCtx?.Request.Method,
            HttpStatusCode = GetInt("HttpStatusCode") ?? httpCtx?.Response?.StatusCode,
            CorrelationId = GetStr("CorrelationId") ?? GetStr("TraceId") ?? httpCtx?.TraceIdentifier,
            ClientIp = GetStr("ClientIp") ?? httpCtx?.Connection.RemoteIpAddress?.ToString(),
            ModuleName = origin.IsPackageOrigin ? (origin.DetectedModuleName ?? origin.PackageName) : moduleName,
            PropertiesJson = props.Count > 0 ? JsonSerializer.Serialize(props) : null,
            OccurredAt = logEvent.Timestamp.UtcDateTime,
            PlatformName = GetStr("PlatformName"),
            TechnologyName = GetStr("TechnologyName"),
            ProgrammingLanguageName = GetStr("ProgrammingLanguageName"),
            ApplicationName = GetStr("ApplicationName"),
            AppVersion = GetStr("AppVersion")
        };

        _reporter.CaptureSerilogEvent(item);
    }

    private static object? Unwrap(LogEventPropertyValue value) => value switch
    {
        ScalarValue sv => sv.Value,
        SequenceValue seq => seq.Elements.Select(Unwrap).ToList(),
        StructureValue st => st.Properties.ToDictionary(p => p.Name, p => Unwrap(p.Value)),
        DictionaryValue dv => dv.Elements.ToDictionary(
            k => Unwrap(k.Key)?.ToString() ?? string.Empty,
            k => Unwrap(k.Value)),
        _ => value.ToString()
    };
}

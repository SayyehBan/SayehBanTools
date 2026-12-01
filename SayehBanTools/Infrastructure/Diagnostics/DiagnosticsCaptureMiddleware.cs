using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Context;
using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// میدلور سراسری ثبت خودکار خطاهای کنترل‌نشده، وضعیت‌های 4xx/5xx و درخواست‌های کند به API_Diagnostics
/// </summary>
public sealed class DiagnosticsCaptureMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDiagnosticsReporter _reporter;
    private readonly DiagnosticsClientOptions _options;

    /// <summary>سازنده میدلور رصد خطاها و هشدارهای HTTP</summary>
    public DiagnosticsCaptureMiddleware(
        RequestDelegate next,
        IDiagnosticsReporter reporter,
        IOptions<DiagnosticsClientOptions> options)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _reporter = reporter ?? throw new ArgumentNullException(nameof(reporter));
        _options = options?.Value ?? new DiagnosticsClientOptions();
    }

    /// <summary>اجرای پایپ‌لاین درخواست و ثبت استثناها، کدهای 4xx/5xx و کندی پاسخ</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.Enabled || IsExcludedPath(context.Request.Path.Value))
        {
            await _next(context);
            return;
        }

        var correlationId = ResolveCorrelationId(context);
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        var requestPath = context.Request.Path.Value ?? "/";
        var httpMethod = context.Request.Method;
        var clientIp = ResolveClientIp(context);
        var sw = Stopwatch.StartNew();

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("RequestPath", requestPath))
        using (LogContext.PushProperty("HttpMethod", httpMethod))
        using (LogContext.PushProperty("ClientIp", clientIp ?? string.Empty))
        {
            try
            {
                await _next(context);
                sw.Stop();

                CaptureResponseSignals(context, requestPath, httpMethod, correlationId, clientIp, sw.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                sw.Stop();
                CaptureUnhandledException(context, ex, requestPath, httpMethod, correlationId, clientIp, sw.ElapsedMilliseconds);

                if (!context.Response.HasStarted)
                {
                    context.Response.Clear();
                    context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    context.Response.ContentType = "application/json; charset=utf-8";

                    var prefix = string.IsNullOrWhiteSpace(_options.ErrorCodePrefix) ? "APP" : _options.ErrorCodePrefix;
                    var payload = JsonSerializer.Serialize(new
                    {
                        errorCode = $"{prefix}_UNHANDLED_EXCEPTION",
                        message = ex.Message,
                        correlationId
                    });
                    await context.Response.WriteAsync(payload);
                }
            }
        }
    }

    private void CaptureUnhandledException(
        HttpContext context,
        Exception ex,
        string requestPath,
        string httpMethod,
        string correlationId,
        string? clientIp,
        long elapsedMs)
    {
        var controllerName = context.GetRouteValue("controller")?.ToString();
        var actionName = context.GetRouteValue("action")?.ToString();
        var hostModule = string.IsNullOrWhiteSpace(controllerName)
            ? null
            : string.IsNullOrWhiteSpace(actionName) ? controllerName : $"{controllerName}.{actionName}";

        var origin = DiagnosticOriginClassifier.Classify(ex, ex.Source, hostModule);
        var prefix = string.IsNullOrWhiteSpace(_options.ErrorCodePrefix) ? "APP" : _options.ErrorCodePrefix;
        var errorCode = origin.IsPackageOrigin
            ? $"SBTOOLS_PKG_UNHANDLED_EXCEPTION"
            : $"{prefix}_UNHANDLED_EXCEPTION";

        Log.ForContext("SkipDiagnosticsSink", true)
            .ForContext("ErrorOrigin", origin.ErrorOrigin)
            .ForContext("PackageName", origin.PackageName ?? string.Empty)
            .Error(ex, "[{ErrorOrigin}] Unhandled exception on {HttpMethod} {RequestPath} (CorrelationId: {CorrelationId})", origin.ErrorOrigin, httpMethod, requestPath, correlationId);

        var rawProps = JsonSerializer.Serialize(new
        {
            ExceptionType = ex.GetType().FullName,
            ElapsedMs = elapsedMs,
            QueryString = context.Request.QueryString.Value,
            HostModule = hostModule
        });

        _reporter.CaptureDiagnosticLog(new DiagnosticLogCaptureItem
        {
            ErrorCode = errorCode,
            ServiceName = _options.ServiceName,
            EventType = (byte)DiagnosticEventType.Error,
            ImportanceLevel = (byte)DiagnosticImportanceLevel.Critical,
            IsDeletable = false,
            LanguageCode = _options.DefaultLanguageCode,
            Title = DiagnosticOriginClassifier.FormatTitleWithOrigin(
                $"خطای بحرانی کنترل‌نشده در {controllerName ?? _options.ServiceName}",
                origin),
            Message = ex.Message,
            ResolutionHint = origin.IsPackageOrigin
                ? $"این خطا از درون پکیج {origin.PackageName} رخ داده است؛ ورودی‌های ارسال‌شده به {origin.DetectedModuleName ?? "متد پکیج"} و StackTrace را بررسی کنید."
                : "لاگ StackTrace و CorrelationId را بررسی کرده و ورودی‌ها یا وابستگی‌های SQL/Redis/Elasticsearch را کنترل کنید.",
            StackTrace = ex.ToString(),
            RequestPath = requestPath,
            HttpMethod = httpMethod,
            HttpStatusCode = 500,
            CorrelationId = correlationId,
            ClientIp = clientIp,
            LogLevel = "Fatal",
            SourceContext = origin.IsPackageOrigin ? (origin.PackageName ?? ex.Source) : ex.Source,
            ModuleName = origin.IsPackageOrigin ? (origin.DetectedModuleName ?? origin.PackageName) : hostModule,
            PropertiesJson = DiagnosticOriginClassifier.MergeOriginProperties(rawProps, origin)
        });
    }

    private void CaptureResponseSignals(
        HttpContext context,
        string requestPath,
        string httpMethod,
        string correlationId,
        string? clientIp,
        long elapsedMs)
    {
        var statusCode = context.Response.StatusCode;
        var controllerName = context.GetRouteValue("controller")?.ToString();
        var actionName = context.GetRouteValue("action")?.ToString();
        var moduleName = string.IsNullOrWhiteSpace(controllerName)
            ? null
            : string.IsNullOrWhiteSpace(actionName) ? controllerName : $"{controllerName}.{actionName}";
        var prefix = string.IsNullOrWhiteSpace(_options.ErrorCodePrefix) ? "APP" : _options.ErrorCodePrefix;

        if (_options.CaptureHttpStatusErrorsAndWarnings && statusCode >= 400)
        {
            var isServerError = statusCode >= 500;
            var errorCode = $"{prefix}_HTTP_{statusCode}";
            var importance = isServerError
                ? DiagnosticImportanceLevel.High
                : statusCode is 401 or 403 or 429
                    ? DiagnosticImportanceLevel.Medium
                    : DiagnosticImportanceLevel.Low;

            _reporter.CaptureDiagnosticLog(new DiagnosticLogCaptureItem
            {
                ErrorCode = errorCode,
                ServiceName = _options.ServiceName,
                EventType = (byte)(isServerError ? DiagnosticEventType.Error : DiagnosticEventType.Warning),
                ImportanceLevel = (byte)importance,
                IsDeletable = !isServerError,
                LanguageCode = _options.DefaultLanguageCode,
                Title = isServerError
                    ? $"خطای سرور (HTTP {statusCode}) در {requestPath}"
                    : $"هشدار پاسخ HTTP {statusCode} در {requestPath}",
                Message = $"درخواست {httpMethod} به مسیر {requestPath} با کد وضعیت {statusCode} در {elapsedMs} میلی‌ثانیه پاسخ داده شد.",
                ResolutionHint = statusCode switch
                {
                    400 => "ساختار بدنه یا پارامترهای ورودی درخواست کلاینت را بررسی کنید.",
                    401 or 403 => "توکن JWT، دسترسی‌ها یا تنظیمات احراز هویت کلاینت را بررسی کنید.",
                    404 => "مسیر فراخوانی‌شده یا شناسه/رکورد درخواستی در دیتابیس یافت نشد.",
                    429 => "محدودیت نرخ درخواست (Rate Limit) فعال شده است؛ تعداد درخواست‌های کلاینت را کنترل کنید.",
                    >= 500 => "وضعیت اتصال دیتابیس، Redis و Elasticsearch یا لاگ‌های Serilog را بررسی کنید.",
                    _ => null
                },
                RequestPath = requestPath,
                HttpMethod = httpMethod,
                HttpStatusCode = statusCode,
                CorrelationId = correlationId,
                ClientIp = clientIp,
                LogLevel = isServerError ? "Error" : "Warning",
                ModuleName = moduleName,
                PropertiesJson = JsonSerializer.Serialize(new
                {
                    ElapsedMs = elapsedMs,
                    QueryString = context.Request.QueryString.Value
                })
            });
        }

        if (_options.CaptureSlowRequests && elapsedMs >= _options.SlowRequestThresholdMs && statusCode < 500)
        {
            _reporter.CaptureDiagnosticLog(new DiagnosticLogCaptureItem
            {
                ErrorCode = $"{prefix}_SLOW_REQUEST",
                ServiceName = _options.ServiceName,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Medium,
                IsDeletable = true,
                LanguageCode = _options.DefaultLanguageCode,
                Title = $"هشدار کندی پاسخ‌دهی ({elapsedMs}ms) در {requestPath}",
                Message = $"درخواست {httpMethod} {requestPath} بیشتر از آستانه {_options.SlowRequestThresholdMs}ms زمان برد ({elapsedMs}ms).",
                ResolutionHint = "عملکرد کوئری SQL، کش Redis یا اتصال Elasticsearch برای این مسیر را بررسی کنید.",
                RequestPath = requestPath,
                HttpMethod = httpMethod,
                HttpStatusCode = statusCode,
                CorrelationId = correlationId,
                ClientIp = clientIp,
                LogLevel = "Warning",
                ModuleName = moduleName,
                PropertiesJson = JsonSerializer.Serialize(new
                {
                    ElapsedMs = elapsedMs,
                    ThresholdMs = _options.SlowRequestThresholdMs,
                    QueryString = context.Request.QueryString.Value
                })
            });
        }
    }

    private bool IsExcludedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        foreach (var prefix in _options.ExcludedPaths)
        {
            if (!string.IsNullOrWhiteSpace(prefix) &&
                path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Correlation-Id", out var headerVal) &&
            !string.IsNullOrWhiteSpace(headerVal))
        {
            return headerVal.ToString();
        }
        return string.IsNullOrWhiteSpace(context.TraceIdentifier)
            ? Guid.NewGuid().ToString("N")
            : context.TraceIdentifier;
    }

    private static string? ResolveClientIp(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwarded) &&
            !string.IsNullOrWhiteSpace(forwarded))
        {
            return forwarded.ToString().Split(',')[0].Trim();
        }
        return context.Connection.RemoteIpAddress?.ToString();
    }
}

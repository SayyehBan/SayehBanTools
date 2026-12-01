using Serilog;
using System.Reflection;
using System.Text.Json;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// پل ارسال خطاها و هشدارهای داخلی پکیج SayehBanTools به سامانه رصد آنلاین API_Diagnostics
/// با برچسب‌گذاری دقیق منشأ (Package: SayehBanTools) جهت تفکیک کامل از خطاهای پروژه میزبان
/// </summary>
public static class PackageDiagnosticsBridge
{
    private const string PackageName = "SayehBanTools";
    private static readonly object SyncLock = new();
    private static volatile IDiagnosticsReporter? _reporter;
    private static volatile DiagnosticsClientOptions? _options;

    [ThreadStatic]
    private static bool _isReporting;

    /// <summary>ثبت Reporter فعال هنگام راه‌اندازی سرویس میزبان</summary>
    public static void RegisterReporter(IDiagnosticsReporter reporter, DiagnosticsClientOptions? options = null)
    {
        if (reporter is null) return;
        lock (SyncLock)
        {
            _reporter = reporter;
            _options = options;
        }
    }

    /// <summary>حذف Reporter هنگام خاموش شدن سرویس میزبان</summary>
    public static void UnregisterReporter(IDiagnosticsReporter reporter)
    {
        if (reporter is null) return;
        lock (SyncLock)
        {
            if (ReferenceEquals(_reporter, reporter))
            {
                _reporter = null;
            }
        }
    }

    /// <summary>ثبت هشدار داخلی پکیج SayehBanTools با منشأ مشخص</summary>
    public static void ReportWarning(
        string module,
        string errorCodeSuffix,
        string message,
        Exception? exception = null,
        string? resolutionHint = null,
        object? extra = null)
        => Report(DiagnosticEventType.Warning, DiagnosticImportanceLevel.Medium, "Warning", module, errorCodeSuffix, message, exception, resolutionHint, extra);

    /// <summary>ثبت خطای داخلی پکیج SayehBanTools با منشأ مشخص</summary>
    public static void ReportError(
        string module,
        string errorCodeSuffix,
        string message,
        Exception? exception = null,
        string? resolutionHint = null,
        object? extra = null)
        => Report(DiagnosticEventType.Error, DiagnosticImportanceLevel.High, "Error", module, errorCodeSuffix, message, exception, resolutionHint, extra);

    private static void Report(
        DiagnosticEventType eventType,
        DiagnosticImportanceLevel importance,
        string serilogLevel,
        string module,
        string errorCodeSuffix,
        string message,
        Exception? exception,
        string? resolutionHint,
        object? extra)
    {
        if (_isReporting) return;
        _isReporting = true;

        try
        {
            var cleanModule = string.IsNullOrWhiteSpace(module) ? "General" : module.Trim();
            var fullModule = $"{PackageName}.{cleanModule}";
            var cleanSuffix = string.IsNullOrWhiteSpace(errorCodeSuffix)
                ? (eventType == DiagnosticEventType.Warning ? "WARNING" : "ERROR")
                : errorCodeSuffix.Trim().ToUpperInvariant().Replace(' ', '_');
            var errorCode = $"SBTOOLS_PKG_{cleanSuffix}";

            var opts = _options;
            var hostServiceName = !string.IsNullOrWhiteSpace(opts?.ServiceName)
                ? opts.ServiceName
                : Assembly.GetEntryAssembly()?.GetName().Name ?? PackageName;
            var languageCode = !string.IsNullOrWhiteSpace(opts?.DefaultLanguageCode)
                ? opts.DefaultLanguageCode
                : "fa";

            var propertiesJson = JsonSerializer.Serialize(new
            {
                ErrorOrigin = "Package",
                PackageName,
                PackageVersion = DiagnosticOriginClassifier.CurrentPackageVersion,
                HostServiceName = hostServiceName,
                Module = fullModule,
                ExceptionType = exception?.GetType().FullName,
                Extra = extra
            });

            var title = eventType == DiagnosticEventType.Warning
                ? $"[Package: {PackageName}] هشدار در {cleanModule}"
                : $"[Package: {PackageName}] خطا در {cleanModule}";

            var finalMessage = string.IsNullOrWhiteSpace(message)
                ? exception?.Message ?? "Package diagnostic event"
                : message;

            var reporter = _reporter;
            if (reporter is not null)
            {
                reporter.CaptureDiagnosticLog(new DiagnosticLogCaptureItem
                {
                    ErrorCode = errorCode,
                    ServiceName = hostServiceName,
                    EventType = (byte)eventType,
                    ImportanceLevel = (byte)importance,
                    IsDeletable = eventType == DiagnosticEventType.Warning,
                    LanguageCode = languageCode,
                    Title = title,
                    Message = finalMessage,
                    ResolutionHint = resolutionHint ?? "این رویداد از درون پکیج SayehBanTools صادر شده است؛ ورودی‌ها و پیکربندی متصل‌شده به متد مربوطه را بررسی کنید.",
                    StackTrace = exception?.ToString(),
                    LogLevel = serilogLevel,
                    SourceContext = fullModule,
                    ModuleName = fullModule,
                    PropertiesJson = propertiesJson
                });

                reporter.CaptureSerilogEvent(new SerilogIngestCaptureItem
                {
                    Level = serilogLevel,
                    ServiceName = hostServiceName,
                    ErrorCode = errorCode,
                    MessageTemplate = "[Package: {PackageName}] {Module}: {Message}",
                    Message = $"{title} - {finalMessage}",
                    Exception = exception?.ToString(),
                    SourceContext = fullModule,
                    ModuleName = fullModule,
                    PropertiesJson = propertiesJson
                });

                var logger = Log.ForContext("SkipDiagnosticsSink", true)
                    .ForContext("ErrorOrigin", "Package")
                    .ForContext("PackageName", PackageName)
                    .ForContext("ErrorCode", errorCode)
                    .ForContext("ModuleName", fullModule);

                if (eventType == DiagnosticEventType.Warning)
                    logger.Warning(exception, "[Package: {PackageName}] {Module}: {Message}", PackageName, cleanModule, finalMessage);
                else
                    logger.Error(exception, "[Package: {PackageName}] {Module}: {Message}", PackageName, cleanModule, finalMessage);
            }
            else
            {
                var logger = Log.ForContext("ErrorOrigin", "Package")
                    .ForContext("PackageName", PackageName)
                    .ForContext("ErrorCode", errorCode)
                    .ForContext("ModuleName", fullModule);

                if (eventType == DiagnosticEventType.Warning)
                    logger.Warning(exception, "[Package: {PackageName}] {Module}: {Message}", PackageName, cleanModule, finalMessage);
                else
                    logger.Error(exception, "[Package: {PackageName}] {Module}: {Message}", PackageName, cleanModule, finalMessage);
            }
        }
        catch
        {
            // خطاهای داخلی خود گزارش‌گر نباید جریان اصلی برنامه را متوقف کند
        }
        finally
        {
            _isReporting = false;
        }
    }
}

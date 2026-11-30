namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// تنظیمات کلاینت خطاگیر و هشدارگیر سایه‌بان (ارسال از طریق SignalR و APIGateway)
/// </summary>
public sealed class DiagnosticsClientOptions
{
    /// <summary>نام بخش تنظیمات در appsettings.json</summary>
    public const string SectionName = "DiagnosticsClient";

    /// <summary>فعال یا غیرفعال بودن ارسال خطاها و هشدارها</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>آدرس پایه APIGateway در شبکه داکر (مثل http://api_gateway)</summary>
    public string GatewayBaseUrl { get; set; } = "http://api_gateway";

    /// <summary>آدرس جایگزین APIGateway هنگام اجرای محلی خارج از کانتینر Docker</summary>
    public string LocalGatewayFallbackUrl { get; set; } = "http://localhost:8095";

    /// <summary>پیشوند مسیر Diagnostics در APIGateway (مثلاً diagnostics برای /diagnostics/api/... و /diagnostics/hubs/diagnostics)</summary>
    public string DiagnosticsRoutePrefix { get; set; } = "diagnostics";

    /// <summary>استفاده از اتصال زنده SignalR برای ارسال لحظه‌ای خطاها و هشدارها به APIGateway</summary>
    public bool UseSignalR { get; set; } = true;

    /// <summary>ارسال جایگزین از طریق HTTP به APIGateway در زمان قطع موقت SignalR</summary>
    public bool FallbackToHttpWhenSignalRDisconnected { get; set; } = true;

    /// <summary>نام سرویس ثبت‌شده در کاتالوگ API_Diagnostics</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>نام اپلیکیشن یا کلاینت گزارش‌دهنده</summary>
    public string ApplicationName { get; set; } = string.Empty;

    /// <summary>نام پلتفرم/سیستم‌عامل (در صورت خالی بودن خودکار تشخیص داده می‌شود)</summary>
    public string? PlatformName { get; set; }

    /// <summary>نام تکنولوژی (مثلاً ASP.NET Core)</summary>
    public string TechnologyName { get; set; } = "ASP.NET Core";

    /// <summary>نام زبان برنامه‌نویسی (مثلاً C#)</summary>
    public string ProgrammingLanguageName { get; set; } = "C#";

    /// <summary>نسخه برنامه (در صورت خالی بودن از Assembly خوانده می‌شود)</summary>
    public string? AppVersion { get; set; }

    /// <summary>کد زبان پیش‌فرض پیام‌ها (۲ حرفی ISO مثل fa یا en)</summary>
    public string DefaultLanguageCode { get; set; } = "fa";

    /// <summary>پیشوند کدهای خطای تولیدشده خودکار (مثلاً LANG یا GW)</summary>
    public string ErrorCodePrefix { get; set; } = string.Empty;

    /// <summary>حداقل سطح Serilog برای ارسال خودکار به API_Diagnostics (Information, Warning, Error, Fatal)</summary>
    public string MinimumSerilogLevel { get; set; } = "Warning";

    /// <summary>انتقال خودکار رویدادهای Serilog به جدول مانیتورینگ DiagnosticLogs و SignalR</summary>
    public bool ForwardSerilogToDiagnosticLogs { get; set; } = true;

    /// <summary>ثبت خودکار پاسخ‌های 4xx و 5xx از Middleware HTTP</summary>
    public bool CaptureHttpStatusErrorsAndWarnings { get; set; } = true;

    /// <summary>ثبت هشدار برای درخواست‌های کندتر از حد آستانه</summary>
    public bool CaptureSlowRequests { get; set; } = true;

    /// <summary>حد آستانه کندی درخواست بر حسب میلی‌ثانیه</summary>
    public int SlowRequestThresholdMs { get; set; } = 1500;

    /// <summary>ثبت خودکار کاتالوگ کدهای خطای پیش‌فرض این سرویس در زمان راه‌اندازی</summary>
    public bool AutoSeedDiagnosticCodes { get; set; } = true;

    /// <summary>تعداد رکورد در هر بسته ارسال Bulk</summary>
    public int BatchSize { get; set; } = 25;

    /// <summary>بازه زمانی ارسال صف پس‌زمینه (ثانیه)</summary>
    public int FlushIntervalSeconds { get; set; } = 2;

    /// <summary>حداکثر ظرفیت صف در حافظه</summary>
    public int MaxQueueCapacity { get; set; } = 5000;

    /// <summary>تایم‌اوت درخواست HTTP به APIGateway (ثانیه)</summary>
    public int HttpTimeoutSeconds { get; set; } = 5;

    /// <summary>مسیرهایی که از مانیتورینگ HTTP مستثنی می‌شوند</summary>
    public string[] ExcludedPaths { get; set; } =
    [
        "/swagger",
        "/scalar",
        "/openapi",
        "/favicon.ico",
        "/health"
    ];
}

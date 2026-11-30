namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// نوع رویداد تشخیصی مطابق قرارداد API_Diagnostics
/// </summary>
public enum DiagnosticEventType : byte
{
    /// <summary>خطا</summary>
    Error = 1,
    /// <summary>هشدار</summary>
    Warning = 2,
    /// <summary>اطلاع‌رسانی</summary>
    Info = 3
}

/// <summary>
/// سطح اهمیت رویداد تشخیصی مطابق قرارداد API_Diagnostics
/// </summary>
public enum DiagnosticImportanceLevel : byte
{
    /// <summary>کم‌اهمیت (قابل پاکسازی)</summary>
    Low = 1,
    /// <summary>متوسط</summary>
    Medium = 2,
    /// <summary>پراهمیت</summary>
    High = 3,
    /// <summary>بحرانی</summary>
    Critical = 4
}

/// <summary>
/// مدل ارسال لاگ به endpoint های DiagnosticLogs/Insert و DiagnosticLogs/BulkMerge
/// </summary>
public sealed class DiagnosticLogCaptureItem
{
    /// <summary>نوع عملیات MERGE (UPSERT یا DELETE)</summary>
    public string? ActionFlag { get; set; } = "UPSERT";
    /// <summary>کد استاندارد خطا یا هشدار</summary>
    public string? ErrorCode { get; set; }
    /// <summary>نام سرویس گزارش‌دهنده</summary>
    public string ServiceName { get; set; } = string.Empty;
    /// <summary>نوع رویداد (1=Error, 2=Warning, 3=Info)</summary>
    public byte EventType { get; set; } = (byte)DiagnosticEventType.Error;
    /// <summary>سطح اهمیت (1=Low .. 4=Critical)</summary>
    public byte ImportanceLevel { get; set; } = (byte)DiagnosticImportanceLevel.Medium;
    /// <summary>آیا لاگ قابل پاکسازی خودکار است</summary>
    public bool? IsDeletable { get; set; }
    /// <summary>کد زبان ۲ حرفی پیام</summary>
    public string LanguageCode { get; set; } = "fa";
    /// <summary>عنوان کوتاه خطا یا هشدار</summary>
    public string? Title { get; set; }
    /// <summary>متن کامل پیام</summary>
    public string Message { get; set; } = string.Empty;
    /// <summary>راهنمای پیشنهادی رفع مشکل</summary>
    public string? ResolutionHint { get; set; }
    /// <summary>پشته خطا (StackTrace)</summary>
    public string? StackTrace { get; set; }
    /// <summary>مسیر درخواست HTTP</summary>
    public string? RequestPath { get; set; }
    /// <summary>متد HTTP</summary>
    public string? HttpMethod { get; set; }
    /// <summary>کد وضعیت HTTP</summary>
    public int? HttpStatusCode { get; set; }
    /// <summary>شناسه همبستگی درخواست</summary>
    public string? CorrelationId { get; set; }
    /// <summary>آدرس IP کلاینت</summary>
    public string? ClientIp { get; set; }
    /// <summary>نام محیط اجرا</summary>
    public string? EnvironmentName { get; set; }
    /// <summary>سطح لاگ</summary>
    public string? LogLevel { get; set; }
    /// <summary>منبع تولید لاگ</summary>
    public string? SourceContext { get; set; }
    /// <summary>قالب پیام</summary>
    public string? MessageTemplate { get; set; }
    /// <summary>نام ماشین یا کانتینر</summary>
    public string? MachineName { get; set; }
    /// <summary>فیلدهای اضافه در قالب JSON</summary>
    public string? PropertiesJson { get; set; }
    /// <summary>نام سیستم‌عامل/پلتفرم</summary>
    public string? PlatformName { get; set; }
    /// <summary>نام تکنولوژی</summary>
    public string? TechnologyName { get; set; }
    /// <summary>نام زبان برنامه‌نویسی</summary>
    public string? ProgrammingLanguageName { get; set; }
    /// <summary>نام اپلیکیشن</summary>
    public string? ApplicationName { get; set; }
    /// <summary>نام ماژول یا کنترلر</summary>
    public string? ModuleName { get; set; }
    /// <summary>نسخه برنامه</summary>
    public string? AppVersion { get; set; }
    /// <summary>زمان وقوع به UTC</summary>
    public DateTime? OccurredAt { get; set; }
}

/// <summary>
/// مدل ارسال لاگ خام به endpoint های SerilogLogs/IngestBulk
/// </summary>
public sealed class SerilogIngestCaptureItem
{
    /// <summary>سطح لاگ Serilog</summary>
    public string Level { get; set; } = "Warning";
    /// <summary>نام سرویس</summary>
    public string ServiceName { get; set; } = string.Empty;
    /// <summary>کد خطا</summary>
    public string? ErrorCode { get; set; }
    /// <summary>قالب پیام Serilog</summary>
    public string? MessageTemplate { get; set; }
    /// <summary>پیام رندر شده</summary>
    public string Message { get; set; } = string.Empty;
    /// <summary>متن Exception</summary>
    public string? Exception { get; set; }
    /// <summary>منبع تولید رویداد</summary>
    public string? SourceContext { get; set; }
    /// <summary>مسیر درخواست HTTP</summary>
    public string? RequestPath { get; set; }
    /// <summary>متد HTTP</summary>
    public string? HttpMethod { get; set; }
    /// <summary>کد وضعیت HTTP</summary>
    public int? HttpStatusCode { get; set; }
    /// <summary>شناسه همبستگی درخواست</summary>
    public string? CorrelationId { get; set; }
    /// <summary>آدرس IP کلاینت</summary>
    public string? ClientIp { get; set; }
    /// <summary>نام محیط اجرا</summary>
    public string? EnvironmentName { get; set; }
    /// <summary>نام ماشین یا کانتینر</summary>
    public string? MachineName { get; set; }
    /// <summary>ویژگی‌های ساختاریافته به JSON</summary>
    public string? PropertiesJson { get; set; }
    /// <summary>زمان وقوع به UTC</summary>
    public DateTime? OccurredAt { get; set; }
    /// <summary>نام پلتفرم</summary>
    public string? PlatformName { get; set; }
    /// <summary>نام تکنولوژی</summary>
    public string? TechnologyName { get; set; }
    /// <summary>نام زبان برنامه‌نویسی</summary>
    public string? ProgrammingLanguageName { get; set; }
    /// <summary>نام اپلیکیشن</summary>
    public string? ApplicationName { get; set; }
    /// <summary>نام ماژول</summary>
    public string? ModuleName { get; set; }
    /// <summary>نسخه برنامه</summary>
    public string? AppVersion { get; set; }
}

/// <summary>
/// مدل تعریف کد خطا/هشدار استاندارد سرویس در کاتالوگ API_Diagnostics
/// </summary>
public sealed class DiagnosticCodeSeedItem
{
    /// <summary>نوع عملیات MERGE</summary>
    public string ActionFlag { get; set; } = "UPSERT";
    /// <summary>کد خطای یکتا</summary>
    public string ErrorCode { get; set; } = string.Empty;
    /// <summary>نام سرویس مالک کد</summary>
    public string? ServiceName { get; set; }
    /// <summary>نوع رویداد</summary>
    public byte EventType { get; set; } = (byte)DiagnosticEventType.Error;
    /// <summary>سطح اهمیت</summary>
    public byte ImportanceLevel { get; set; } = (byte)DiagnosticImportanceLevel.Medium;
    /// <summary>آیا قابل حذف است</summary>
    public bool IsDeletable { get; set; } = true;
    /// <summary>کد زبان مبدأ</summary>
    public string LanguageCode { get; set; } = "fa";
    /// <summary>عنوان کد خطا</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>توضیحات تکمیلی</summary>
    public string? Description { get; set; }
    /// <summary>مراحل رفع مشکل</summary>
    public string? ResolutionSteps { get; set; }
    /// <summary>وضعیت فعال بودن</summary>
    public bool IsActive { get; set; } = true;
}

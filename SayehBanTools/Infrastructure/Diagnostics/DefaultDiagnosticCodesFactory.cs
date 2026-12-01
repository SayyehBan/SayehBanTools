namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// تولیدکننده خودکار کاتالوگ کدهای خطا و هشدار استاندارد برای هر میکروسرویس بدون نیاز به تکرار کد
/// </summary>
public static class DefaultDiagnosticCodesFactory
{
    /// <summary>
    /// ساخت لیست کدهای استاندارد (Unhandled, HTTP 500/400/404/429, Slow Request) بر اساس نام سرویس و پیشوند
    /// </summary>
    public static IReadOnlyList<DiagnosticCodeSeedItem> CreateStandardServiceCodes(
        string serviceName,
        string errorCodePrefix,
        string languageCode = "fa")
    {
        var svc = string.IsNullOrWhiteSpace(serviceName) ? "Service" : serviceName.Trim();
        var prefix = string.IsNullOrWhiteSpace(errorCodePrefix)
            ? svc.ToUpperInvariant().Replace("API_", "").Replace("-", "_")
            : errorCodePrefix.Trim().ToUpperInvariant();
        var lang = string.IsNullOrWhiteSpace(languageCode) ? "fa" : languageCode.Trim().ToLowerInvariant();

        return
        [
            new()
            {
                ErrorCode = $"{prefix}_UNHANDLED_EXCEPTION",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Error,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Critical,
                IsDeletable = false,
                LanguageCode = lang,
                Title = $"خطای بحرانی کنترل‌نشده در سرویس {svc}",
                Description = $"یک استثنای پیش‌بینی‌نشده در حین پردازش درخواست در {svc} رخ داده است.",
                ResolutionSteps = "1. جزئیات StackTrace و CorrelationId را در صفحه لاگ‌ها بررسی کنید.\n2. وضعیت اتصال SQL Server، Redis و Elasticsearch را کنترل نمایید."
            },
            new()
            {
                ErrorCode = $"{prefix}_HTTP_500",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Error,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.High,
                IsDeletable = false,
                LanguageCode = lang,
                Title = $"خطای داخلی سرور (HTTP 500) در سرویس {svc}",
                Description = "کنترلر یا سرویس هنگام عملیات با خطای سمت سرور مواجه شده و کد 500 برگردانده است.",
                ResolutionSteps = "1. لاگ متناظر Serilog را با CorrelationId بررسی کنید.\n2. صحت کوئری‌های دیتابیس و سرویس‌های وابسته را چک کنید."
            },
            new()
            {
                ErrorCode = $"{prefix}_HTTP_400",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Low,
                IsDeletable = true,
                LanguageCode = lang,
                Title = $"درخواست نامعتبر یا خطای اعتبارسنجی (HTTP 400) در {svc}",
                Description = "پارامترهای ورودی درخواست با قوانین ModelState یا اعتبارسنجی سرویس مطابقت ندارد.",
                ResolutionSteps = "مقادیر ورودی QueryString یا Body ارسال‌شده از سمت کلاینت را بررسی کنید."
            },
            new()
            {
                ErrorCode = $"{prefix}_HTTP_404",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Low,
                IsDeletable = true,
                LanguageCode = lang,
                Title = $"داده یا مسیر یافت نشد (HTTP 404) در {svc}",
                Description = "مسیر فراخوانی‌شده یا رکورد درخواستی در پایگاه داده یا کش یافت نشد.",
                ResolutionSteps = "1. مسیر API و پارامترها را کنترل کنید.\n2. در صورت نیاز کش سرویس را بازخوانی کنید."
            },
            new()
            {
                ErrorCode = $"{prefix}_HTTP_429",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Medium,
                IsDeletable = true,
                LanguageCode = lang,
                Title = $"عبور از محدودیت نرخ درخواست (HTTP 429) در {svc}",
                Description = "تعداد درخواست‌های کلاینت از سقف مجاز Rate Limit فراتر رفته است.",
                ResolutionSteps = "الگوی فراخوانی کلاینت (Retry/Polling) یا قوانین IpRateLimiting را بررسی کنید."
            },
            new()
            {
                ErrorCode = $"{prefix}_SLOW_REQUEST",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Medium,
                IsDeletable = true,
                LanguageCode = lang,
                Title = $"هشدار کندی پاسخ‌دهی در سرویس {svc}",
                Description = "زمان پاسخ‌گویی درخواست از آستانه استاندارد فراتر رفته است.",
                ResolutionSteps = "وضعیت کش Redis، تاخیر Elasticsearch یا فشار روی SQL Server را بررسی نمایید."
            },
            new()
            {
                ErrorCode = "SBTOOLS_PKG_UNHANDLED_EXCEPTION",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Error,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Critical,
                IsDeletable = false,
                LanguageCode = lang,
                Title = $"[Package: SayehBanTools] خطای کنترل‌نشده درون پکیج SayehBanTools",
                Description = "یک استثنای کنترل‌نشده از درون متدهای پکیج SayehBanTools پرتاب شده است.",
                ResolutionSteps = "1. بخش PropertiesJson (فیلد PackageName و DetectedModule) را بررسی کنید.\n2. ورودی‌های ارسالی پروژه میزبان به متد پکیج را کنترل نمایید."
            },
            new()
            {
                ErrorCode = "SBTOOLS_PKG_WARNING",
                ServiceName = svc,
                EventType = (byte)DiagnosticEventType.Warning,
                ImportanceLevel = (byte)DiagnosticImportanceLevel.Medium,
                IsDeletable = true,
                LanguageCode = lang,
                Title = $"[Package: SayehBanTools] هشدار داخلی پکیج SayehBanTools",
                Description = "یکی از ابزارهای پکیج SayehBanTools با هشدار مواجه شده است.",
                ResolutionSteps = "جزئیات ModuleName و PropertiesJson را در داشبورد مانیتورینگ بررسی کنید."
            }
        ];
    }
}

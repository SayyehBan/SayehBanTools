using System.Text.Json;

namespace SayehBanTools.Model.Entities;

/// <summary>
/// مدل مشترک زبان‌های رایج در هر کشور (ارتباط یک‌به‌چند کشور و زبان‌ها)
/// </summary>
public class CountrySpokenLanguageDto
{
    public int? LanguageID { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? LanguageCodeRegion { get; set; }
    public string? LanguageName { get; set; }
    public string? LocalizedLanguageNames { get; set; }
    public string TextDirection { get; set; } = "ltr";
    public bool IsOfficial { get; set; }
    public bool IsPrimary { get; set; }
}

/// <summary>
/// مدل جامع مشترک کشور جهت استفاده در تمام میکروسرویس‌ها بدون نیاز به تکرار مدل
/// </summary>
public class CountryInfoDto
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public int CountryNameId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string? IsoAlpha3 { get; set; }
    public string CountryName { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    public string? NationalityName { get; set; }
    public string? PhoneCode { get; set; }
    public string? CurrencyCode { get; set; }
    public string? CurrencySymbol { get; set; }
    public string? CurrencyName { get; set; }
    public string? DefaultTimeZoneId { get; set; }
    public string? TimeZonesJson { get; set; }
    public string DefaultCalendarType { get; set; } = "Gregorian";
    public string? CalendarTypesJson { get; set; }
    public int YearOffset { get; set; }
    public string DefaultLanguageCode { get; set; } = "en";
    public int? DefaultLanguageID { get; set; }
    public string? DefaultLanguageName { get; set; }
    public string? DefaultLanguageNativeName { get; set; }
    public string TextDirection { get; set; } = "ltr";
    public string? SpokenLanguagesJson { get; set; }
    public bool IsApproved { get; set; } = true;
    public bool IsVisible { get; set; } = true;

    /// <summary>فهرست استانداردهای زمانی کشور (استخراج‌شده از TimeZonesJson)</summary>
    public List<string> TimeZones
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(TimeZonesJson))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(TimeZonesJson, JsonOpts);
                    if (parsed is { Count: > 0 }) return parsed;
                }
                catch { /* fallback */ }
            }
            return string.IsNullOrWhiteSpace(DefaultTimeZoneId) ? [] : [DefaultTimeZoneId];
        }
    }

    /// <summary>فهرست نوع‌های گاه‌شمار کشور (استخراج‌شده از CalendarTypesJson)</summary>
    public List<string> CalendarTypes
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(CalendarTypesJson))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(CalendarTypesJson, JsonOpts);
                    if (parsed is { Count: > 0 }) return parsed;
                }
                catch { /* fallback */ }
            }
            return string.IsNullOrWhiteSpace(DefaultCalendarType) ? ["Gregorian"] : [DefaultCalendarType];
        }
    }

    /// <summary>فهرست زبان‌های رایج در کشور (استخراج‌شده از SpokenLanguagesJson)</summary>
    public List<CountrySpokenLanguageDto> SpokenLanguages
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SpokenLanguagesJson)) return [];
            try
            {
                return JsonSerializer.Deserialize<List<CountrySpokenLanguageDto>>(SpokenLanguagesJson, JsonOpts) ?? [];
            }
            catch
            {
                return [];
            }
        }
    }
}

/// <summary>
/// مدل مشترک آیتم استاندارد زمانی هر کشور برای کامپوننت انتخابگر موقعیت زمانی
/// </summary>
public class CountryTimeZoneItemDto
{
    public int CountryNameId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public bool IsDefault { get; set; }
    public string DefaultCalendarType { get; set; } = "Gregorian";
    public string DefaultLanguageCode { get; set; } = "en";
    public string TextDirection { get; set; } = "ltr";
}

/// <summary>
/// مدل مشترک پیش‌شماره تلفن کشورها برای پیامک و شماره‌گیری
/// </summary>
public class CountryPhoneCodeItemDto
{
    public int CountryNameId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    public string PhoneCode { get; set; } = string.Empty;
    public string DefaultLanguageCode { get; set; } = "en";
    public string TextDirection { get; set; } = "ltr";
}

/// <summary>
/// مدل مشترک ارتباط یک‌به‌چند کشور و زبان به‌همراه تنظیمات تحلیلگر زبان
/// </summary>
public class CountryLanguageDetailDto
{
    public int CountryLanguageId { get; set; }
    public int CountryNameId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string? CountryNativeName { get; set; }
    public int? LanguageID { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? LanguageCodeRegion { get; set; }
    public string? LanguageName { get; set; }
    public string? LocalizedLanguageNames { get; set; }
    public string TextDirection { get; set; } = "ltr";
    public string? AnalyzerName { get; set; }
    public string? Tokenizer { get; set; }
    public string? Filters { get; set; }
    public bool IsOfficial { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>
/// مدل مشترک زبان به همراه اطلاعات کشور مرجع، پیش‌شماره، موقعیت زمانی و نوع گاه‌شمار
/// </summary>
public class LanguageWithCountryDto
{
    public int LanguageID { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? LanguageCodeRegion { get; set; }
    public string LocalizedLanguageNames { get; set; } = string.Empty;
    public string LanguageName { get; set; } = string.Empty;
    public string TextDirection { get; set; } = "ltr";
    public int? CountryNameId { get; set; }
    public string? CountryCode { get; set; }
    public string? CountryName { get; set; }
    public string? PhoneCode { get; set; }
    public string? DefaultTimeZoneId { get; set; }
    public string? DefaultCalendarType { get; set; }
    public int? YearOffset { get; set; }
    public string? AnalyzerName { get; set; }
    public string? Tokenizer { get; set; }
    public string? Filters { get; set; }
}

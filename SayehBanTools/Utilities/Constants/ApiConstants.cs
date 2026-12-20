namespace SayehBanTools.Utilities.Constants;
/// <summary>
/// ثابت های API
/// </summary>
public class ApiConstants
{
    /// <summary>
    /// مقدار پیش‌فرض برای آدرس API.
    /// </summary>
    public const string DefaultApiLink = "http://localhost:90";

    /// <summary>
    /// مقدار پیش‌فرض برای مسیر API دریافت تمام زبانها
    /// </summary>
    public const string ApiAddressLanguageCodeList = "api/LanguagesCode/LanguageCodeList";
    /// <summary>
    /// آدرس API دریافت تمام تنظیمات زبان
    /// </summary>
    public const string ApiAddressLanguageSettingsGetAll = "api/LanguageSettings/LanguageSettingsGetAll";
    /// <summary>آدرس API دریافت لیست کامل کشورها</summary>
    public const string ApiAddressCountriesGetAll = "api/Countries/GetAll";
    /// <summary>آدرس API دریافت یک کشور با شناسه یا کد</summary>
    public const string ApiAddressCountriesGetById = "api/Countries/GetById";
    /// <summary>آدرس API واکشی گروهی کشورها بر اساس آرایه شناسه‌ها</summary>
    public const string ApiAddressCountriesGetByIds = "api/Countries/GetByIds";
    /// <summary>آدرس API جستجوی کشورها</summary>
    public const string ApiAddressCountriesSearch = "api/Countries/Search";
    /// <summary>آدرس API دریافت زبان‌های کشور</summary>
    public const string ApiAddressCountriesGetLanguages = "api/Countries/GetLanguages";
    /// <summary>آدرس API دریافت استانداردهای زمانی کشورها</summary>
    public const string ApiAddressCountriesGetTimeZones = "api/Countries/GetTimeZones";
    /// <summary>آدرس API دریافت پیش‌شماره‌های کشورها</summary>
    public const string ApiAddressCountriesGetPhoneCodes = "api/Countries/GetPhoneCodes";
    /// <summary>آدرس API دریافت لیست زبان‌ها همراه با کشور و تنظیمات</summary>
    public const string ApiAddressLanguagesGetWithCountries = "api/LanguagesCode/GetWithCountries";
}

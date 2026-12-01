using RestSharp;
using System.Text.Json;

namespace SayehBanTools.API.Calendar;

/// <summary>
/// کلاینت ساده و یک‌خطی برای فراخوانی سرویس API_Calendar در سایت‌ها و میکروسرویس‌ها
/// </summary>
public static class CalendarApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// دریافت متن آماده بنر تقویم روز با مناسبت به زبان دلخواه با یک دستور ساده
    /// مثال خروجی: "تاریخ 2585/09/25 - روز پژوهش و فناوری"
    /// </summary>
    public static async Task<string> GetDayBannerTextAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        int? countryNameId = null,
        DateTime? utcDate = null,
        bool nativeDigits = false,
        bool includeHolidayTag = true,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var banner = await GetDayBannerAsync(
            apiBaseUrl,
            languageCode,
            countryNameId,
            utcDate,
            client,
            cancellationToken);

        if (banner == null)
            return string.Empty;

        var baseText = nativeDigits ? banner.BannerTextNativeDigits : banner.BannerText;
        if (!includeHolidayTag || !banner.IsHoliday || string.IsNullOrWhiteSpace(banner.HolidayTypeTitle))
            return baseText;

        return $"{baseText} ({banner.HolidayTypeTitle})";
    }

    /// <summary>
    /// دریافت مدل بنر تقویم روز (تاریخ، مناسبت کشوری، مناسبت جهانی، نوع تعطیلی)
    /// </summary>
    public static async Task<CalendarDayBannerDto?> GetDayBannerAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        int? countryNameId = null,
        DateTime? utcDate = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = CreateRequest(
            apiBaseUrl,
            "api/Calendar/GetDayBanner",
            languageCode,
            countryNameId,
            utcDate,
            client);

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return null;

        return JsonSerializer.Deserialize<CalendarDayBannerDto>(response.Content, JsonOptions);
    }

    /// <summary>
    /// دریافت اطلاعات کامل روز تقویم (معادل time.ir) برحسب کد زبان و کشور
    /// </summary>
    public static async Task<CalendarDayInfoDto?> GetTodayAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        int? countryNameId = null,
        DateTime? utcDate = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = CreateRequest(
            apiBaseUrl,
            "api/Calendar/GetToday",
            languageCode,
            countryNameId,
            utcDate,
            client);

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return null;

        return JsonSerializer.Deserialize<CalendarDayInfoDto>(response.Content, JsonOptions);
    }

    /// <summary>
    /// دریافت تقویم ماهانه کامل (روزها، مناسبت‌های کشوری و جهانی، تعطیلات هفتگی و مراسمی)
    /// </summary>
    public static async Task<CalendarMonthViewDto?> GetMonthCalendarAsync(
        string apiBaseUrl,
        int? year = null,
        int? month = null,
        string languageCode = "fa",
        int? countryNameId = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiBaseUrl))
            throw new ArgumentException("آدرس سرویس API تقویم نمی‌تواند خالی باشد.", nameof(apiBaseUrl));

        client ??= new RestClient(apiBaseUrl.TrimEnd('/'), opts =>
        {
            opts.Timeout = TimeSpan.FromSeconds(10);
        });

        var request = new RestRequest("api/Calendar/GetMonthCalendar", Method.Get);
        request.AddQueryParameter("languageCode", string.IsNullOrWhiteSpace(languageCode) ? "fa" : languageCode.Trim().ToLowerInvariant());
        if (year.HasValue) request.AddQueryParameter("year", year.Value);
        if (month.HasValue) request.AddQueryParameter("month", month.Value);
        if (countryNameId.HasValue) request.AddQueryParameter("countryNameId", countryNameId.Value);

        var response = await client.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return null;

        return JsonSerializer.Deserialize<CalendarMonthViewDto>(response.Content, JsonOptions);
    }

    internal static (IRestClient Client, RestRequest Request) CreateRequest(
        string apiBaseUrl,
        string endpointPath,
        string languageCode,
        int? countryNameId,
        DateTime? utcDate,
        IRestClient? client)
    {
        if (string.IsNullOrWhiteSpace(apiBaseUrl))
            throw new ArgumentException("آدرس سرویس API تقویم نمی‌تواند خالی باشد.", nameof(apiBaseUrl));

        client ??= new RestClient(apiBaseUrl.TrimEnd('/'), opts =>
        {
            opts.Timeout = TimeSpan.FromSeconds(10);
        });

        var request = new RestRequest(endpointPath.TrimStart('/'), Method.Get);
        request.AddQueryParameter("languageCode", string.IsNullOrWhiteSpace(languageCode) ? "fa" : languageCode.Trim().ToLowerInvariant());
        if (countryNameId.HasValue)
            request.AddQueryParameter("countryNameId", countryNameId.Value);
        if (utcDate.HasValue)
            request.AddQueryParameter("utcDate", utcDate.Value.ToUniversalTime().ToString("O"));

        return (client, request);
    }
}

using RestSharp;
using SayehBanTools.Model.Entities;
using SayehBanTools.Utilities.Constants;
using System.Text.Json;

namespace SayehBanTools.API.Language;

/// <summary>
/// کلاینت مشترک فراخوانی سرویس کشورها، زبان‌های کشور، پیش‌شماره‌ها و مناطق زمانی از API_Language
/// </summary>
public static class CountriesApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>دریافت لیست کامل کشورها از API_Language</summary>
    public static async Task<List<CountryInfoDto>> GetAllCountriesAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        bool onlyActive = true,
        string? search = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesGetAll, client);
        request.AddQueryParameter("languageCode", languageCode);
        request.AddQueryParameter("onlyActive", onlyActive.ToString().ToLowerInvariant());
        if (!string.IsNullOrWhiteSpace(search))
            request.AddQueryParameter("search", search.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryInfoDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>دریافت اطلاعات کامل یک کشور بر اساس شناسه یا کد دوحرفی</summary>
    public static async Task<CountryInfoDto?> GetCountryByIdAsync(
        string apiBaseUrl,
        int? countryNameId = null,
        string? countryCode = null,
        string languageCode = "fa",
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesGetById, client);
        request.AddQueryParameter("languageCode", languageCode);
        if (countryNameId.HasValue && countryNameId.Value > 0)
            request.AddQueryParameter("countryNameId", countryNameId.Value.ToString());
        if (!string.IsNullOrWhiteSpace(countryCode))
            request.AddQueryParameter("countryCode", countryCode.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return null;

        return JsonSerializer.Deserialize<CountryInfoDto>(response.Content, JsonOptions);
    }

    /// <summary>واکشی گروهی کشورها با ارسال آرایه شناسه‌ها از API_Language (Redis -> Elasticsearch -> SQL)</summary>
    public static async Task<List<CountryInfoDto>> GetCountriesByIdsAsync(
        string apiBaseUrl,
        IEnumerable<int> ids,
        string languageCode = "fa",
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = ids.Where(x => x > 0).Distinct().ToList();
        if (distinctIds.Count == 0) return [];

        var baseUri = (apiBaseUrl ?? ApiConstants.DefaultApiLink).TrimEnd('/');
        var restClient = client ?? new RestClient(baseUri, configureRestClient: options =>
        {
            options.Timeout = TimeSpan.FromSeconds(10);
        });
        var request = new RestRequest(ApiConstants.ApiAddressCountriesGetByIds, Method.Post);
        request.AddJsonBody(new { ids = distinctIds, languageCode });

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryInfoDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>جستجوی کشورها در API_Language</summary>
    public static async Task<List<CountryInfoDto>> SearchCountriesAsync(
        string apiBaseUrl,
        string? search = null,
        string languageCode = "fa",
        int maxResults = 50,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesSearch, client);
        request.AddQueryParameter("languageCode", languageCode);
        request.AddQueryParameter("maxResults", maxResults.ToString());
        if (!string.IsNullOrWhiteSpace(search))
            request.AddQueryParameter("search", search.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryInfoDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>دریافت لیست زبان‌های رایج یک کشور (ارتباط یک‌به‌چند)</summary>
    public static async Task<List<CountryLanguageDetailDto>> GetCountryLanguagesAsync(
        string apiBaseUrl,
        int? countryNameId = null,
        string? countryCode = null,
        string uiLanguageCode = "fa",
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesGetLanguages, client);
        request.AddQueryParameter("uiLanguageCode", uiLanguageCode);
        if (countryNameId.HasValue && countryNameId.Value > 0)
            request.AddQueryParameter("countryNameId", countryNameId.Value.ToString());
        if (!string.IsNullOrWhiteSpace(countryCode))
            request.AddQueryParameter("countryCode", countryCode.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryLanguageDetailDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>دریافت لیست استانداردهای زمانی کشورها</summary>
    public static async Task<List<CountryTimeZoneItemDto>> GetTimeZonesAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        string? search = null,
        string? countryCode = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesGetTimeZones, client);
        request.AddQueryParameter("languageCode", languageCode);
        if (!string.IsNullOrWhiteSpace(search))
            request.AddQueryParameter("search", search.Trim());
        if (!string.IsNullOrWhiteSpace(countryCode))
            request.AddQueryParameter("countryCode", countryCode.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryTimeZoneItemDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>دریافت لیست پیش‌شماره تلفن کشورها (برای پیامک و شماره‌گیری)</summary>
    public static async Task<List<CountryPhoneCodeItemDto>> GetPhoneCodesAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        string? search = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressCountriesGetPhoneCodes, client);
        request.AddQueryParameter("languageCode", languageCode);
        if (!string.IsNullOrWhiteSpace(search))
            request.AddQueryParameter("search", search.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<CountryPhoneCodeItemDto>>(response.Content, JsonOptions) ?? [];
    }

    /// <summary>دریافت لیست زبان‌ها به همراه کشور، پیش‌شماره، موقعیت زمانی و نوع گاه‌شمار</summary>
    public static async Task<List<LanguageWithCountryDto>> GetLanguagesWithCountriesAsync(
        string apiBaseUrl,
        string languageCode = "fa",
        string? search = null,
        IRestClient? client = null,
        CancellationToken cancellationToken = default)
    {
        var (restClient, request) = BuildRequest(apiBaseUrl, ApiConstants.ApiAddressLanguagesGetWithCountries, client);
        request.AddQueryParameter("languageCode", languageCode);
        if (!string.IsNullOrWhiteSpace(search))
            request.AddQueryParameter("search", search.Trim());

        var response = await restClient.ExecuteAsync(request, cancellationToken);
        if (!response.IsSuccessful || string.IsNullOrWhiteSpace(response.Content))
            return [];

        return JsonSerializer.Deserialize<List<LanguageWithCountryDto>>(response.Content, JsonOptions) ?? [];
    }

    private static (IRestClient Client, RestRequest Request) BuildRequest(
        string apiBaseUrl,
        string relativePath,
        IRestClient? existingClient)
    {
        var baseUri = (apiBaseUrl ?? ApiConstants.DefaultApiLink).TrimEnd('/');
        var restClient = existingClient ?? new RestClient(baseUri, configureRestClient: options =>
        {
            options.Timeout = TimeSpan.FromSeconds(10);
        });
        return (restClient, new RestRequest(relativePath, Method.Get));
    }
}

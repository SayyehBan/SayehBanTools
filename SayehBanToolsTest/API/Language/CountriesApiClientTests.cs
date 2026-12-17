using SayehBanTools.API.Language;
using SayehBanTools.Model.Entities;
using System.Net;
using System.Text;
using RestSharp;
using Xunit;

namespace SayehBanToolsTest.API.Language;

public class CountriesApiClientTests
{
    [Fact]
    public void CountryInfoDto_ParsesJsonPropertiesCleanly()
    {
        var dto = new CountryInfoDto
        {
            CountryNameId = 103,
            CountryCode = "IR",
            IsoAlpha3 = "IRN",
            CountryName = "ایران",
            NativeName = "ایران",
            NationalityName = "ایرانی",
            PhoneCode = "+98",
            CurrencyCode = "IRR",
            DefaultTimeZoneId = "Asia/Tehran",
            TimeZonesJson = "[\"Asia/Tehran\"]",
            DefaultCalendarType = "Shahanshahi",
            CalendarTypesJson = "[\"Shahanshahi\",\"Gregorian\"]",
            YearOffset = 1180,
            DefaultLanguageCode = "fa",
            TextDirection = "rtl",
            SpokenLanguagesJson = "[{\"languageID\":1,\"languageCode\":\"fa\",\"languageName\":\"پارسی\",\"textDirection\":\"rtl\",\"isOfficial\":true,\"isPrimary\":true}]"
        };

        Assert.Single(dto.TimeZones);
        Assert.Equal("Asia/Tehran", dto.TimeZones[0]);
        Assert.Equal(2, dto.CalendarTypes.Count);
        Assert.Equal("Shahanshahi", dto.CalendarTypes[0]);
        Assert.Single(dto.SpokenLanguages);
        Assert.Equal("fa", dto.SpokenLanguages[0].LanguageCode);
        Assert.True(dto.SpokenLanguages[0].IsPrimary);
    }

    [Fact]
    public async Task GetAllCountriesAsync_DeserializesResponse()
    {
        var json = "[{\"countryNameId\":103,\"countryCode\":\"IR\",\"countryName\":\"ایران\",\"phoneCode\":\"+98\",\"defaultCalendarType\":\"Shahanshahi\",\"yearOffset\":1180,\"defaultLanguageCode\":\"fa\",\"textDirection\":\"rtl\"}]";
        var handler = new StubHttpHandler(HttpStatusCode.OK, json);
        var restClient = new RestClient(new RestClientOptions("http://localhost:8104") { ConfigureMessageHandler = _ => handler });

        var list = await CountriesApiClient.GetAllCountriesAsync("http://localhost:8104", "fa", client: restClient, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Single(list);
        Assert.Equal(103, list[0].CountryNameId);
        Assert.Equal("+98", list[0].PhoneCode);
        Assert.Equal("Shahanshahi", list[0].DefaultCalendarType);
    }

    private sealed class StubHttpHandler(HttpStatusCode statusCode, string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            });
        }
    }
}

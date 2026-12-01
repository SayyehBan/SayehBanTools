using Moq;
using RestSharp;
using SayehBanTools.API.Calendar;
using SayehBanTools.ConfigureService.Extentions;
using SayehBanTools.Utilities.Helper;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace SayehBanToolsTest.API.Calendar;

public class CalendarApiClientAndExtensionsTests
{
    [Fact]
    public async Task GetDayBannerTextAsync_ReturnsFormattedTextWithHolidayTag()
    {
        var json = """
        {
          "languageCode": "fa",
          "countryNameId": 103,
          "calendarType": "Shahanshahi",
          "formattedDate": "2585/09/25",
          "formattedDateNativeDigits": "۲۵۸۵/۰۹/۲۵",
          "nationalOccasion": "روز پژوهش و فناوری",
          "globalOccasion": null,
          "isWeeklyHoliday": false,
          "isCeremonialHoliday": false,
          "isHoliday": false,
          "holidayTypeTitle": "عادی",
          "occasionScopeTitle": "کشوری",
          "bannerText": "تاریخ 2585/09/25 روز پژوهش و فناوری",
          "bannerTextNativeDigits": "تاریخ ۲۵۸۵/۰۹/۲۵ روز پژوهش و فناوری"
        }
        """;

        var mockClient = new Mock<IRestClient>();
        mockClient
            .Setup(c => c.ExecuteAsync(It.IsAny<RestRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RestResponse(new RestRequest())
            {
                StatusCode = HttpStatusCode.OK,
                ResponseStatus = ResponseStatus.Completed,
                IsSuccessStatusCode = true,
                Content = json
            });

        var result = await CalendarApiClient.GetDayBannerTextAsync(
            "http://localhost:8098",
            "fa",
            client: mockClient.Object);

        Assert.Equal("تاریخ 2585/09/25 روز پژوهش و فناوری", result);
    }

    [Fact]
    public void RuntimeEnvironmentHelper_ResolvesHostCorrectlyOutsideContainer()
    {
        var resolved = RuntimeEnvironmentHelper.ResolveServiceUrl("https://host.docker.internal:9200");
        Assert.StartsWith("https://", resolved, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ScalarAndSwaggerExtensions_RegisterServicesWithoutError()
    {
        var services = new ServiceCollection();
        services.AddSayehBanScalar("Test API");
        services.AddSayehBanSwagger("NonExisting.xml", "Test API");
        Assert.NotEmpty(services);
    }
}

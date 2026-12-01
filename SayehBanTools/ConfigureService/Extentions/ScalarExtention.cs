using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// کلاس افزودنی برای پیکربندی Scalar OpenAPI
/// </summary>
public static class ScalarExtention
{
    /// <summary>
    /// افزودن سرویس Scalar به کانتینر DI با پشتیبانی از Bearer JWT
    /// </summary>
    public static IServiceCollection AddScalarService(
        this IServiceCollection services,
        string title = "مستندات API سایه بان",
        string version = "v1",
        string description = "API documentation for the application")
        => services.AddSayehBanScalar(title, version, description);

    /// <summary>
    /// افزودن سرویس Scalar به کانتینر DI با پشتیبانی از Bearer JWT
    /// </summary>
    public static IServiceCollection AddSayehBanScalar(
        this IServiceCollection services,
        string title = "مستندات API سایه بان",
        string version = "v1",
        string description = "API documentation for the application")
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info.Title = title;
                doc.Info.Version = version;
                doc.Info.Description = description;

                doc.Components ??= new OpenApiComponents();
                doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "JWT Authorization header using the Bearer scheme. Enter your token below (without 'Bearer')."
                };

                doc.Security ??= new List<OpenApiSecurityRequirement>();
                return Task.CompletedTask;
            });
        });

        return services;
    }
}

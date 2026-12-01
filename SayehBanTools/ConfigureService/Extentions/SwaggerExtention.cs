using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using System.Reflection;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// اتصال فایل XML به مستندات OpenAPI و افزودن احراز هویت Bearer برای Swagger UI
/// </summary>
public static class SwaggerExtention
{
    /// <summary>
    /// افزودن Swagger به سرویس‌ها
    /// </summary>
    public static IServiceCollection AddSwaggerService(
        this IServiceCollection services,
        string? xmlFileName = null,
        string title = "مستندات API سایه بان",
        string version = "v1",
        string description = "API documentation for the application with JWT authentication")
        => services.AddSayehBanSwagger(xmlFileName, title, version, description);

    /// <summary>
    /// افزودن Swagger به سرویس‌ها با فایل XML خودکار و پشتیبانی از JWT Bearer
    /// </summary>
    public static IServiceCollection AddSayehBanSwagger(
        this IServiceCollection services,
        string? xmlFileName = null,
        string title = "مستندات API سایه بان",
        string version = "v1",
        string description = "API documentation for the application with JWT authentication")
    {
        ArgumentNullException.ThrowIfNull(services);

        var resolvedXmlFile = string.IsNullOrWhiteSpace(xmlFileName)
            ? $"{Assembly.GetEntryAssembly()?.GetName().Name}.xml"
            : xmlFileName.Trim();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(version, new OpenApiInfo
            {
                Title = title,
                Version = version,
                Description = description
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\""
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });

            var xmlPath = Path.Combine(AppContext.BaseDirectory, resolvedXmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
            else
            {
                Console.WriteLine($"Warning: XML documentation file not found at: {xmlPath}");
            }
        });

        return services;
    }
}

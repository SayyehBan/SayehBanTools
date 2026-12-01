using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace SayehBanTools.ConfigureService.Extentions;

/// <summary>
/// متدهای کمکی برای احراز هویت JWT Bearer در میکروسرویس‌های سایه‌بان
/// </summary>
public static class AddAuthenticationJWTExtention
{
    /// <summary>
    /// افزودن احراز هویت JWT از طریق بخش AppSettings در IConfiguration
    /// </summary>
    public static IServiceCollection AddSayehBanJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "AppSettings")
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(sectionName);
        return services.AddSayehBanJwtAuthentication(
            section["JwtIssuer"],
            section["JwtAudience"],
            section["JwtKey"]);
    }

    /// <summary>
    /// افزودن احراز هویت JWT با مقادیر Issuer، Audience و Key
    /// </summary>
    public static IServiceCollection AddSayehBanJwtAuthentication(
        this IServiceCollection services,
        string? jwtIssuer,
        string? jwtAudience,
        string? jwtKey)
    {
        ArgumentNullException.ThrowIfNull(services);

        var issuer = jwtIssuer ?? throw new InvalidOperationException("JwtIssuer is not configured");
        var audience = jwtAudience ?? throw new InvalidOperationException("JwtAudience is not configured");
        var key = jwtKey ?? throw new InvalidOperationException("JwtKey is not configured");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
            };
        });

        return services;
    }
}

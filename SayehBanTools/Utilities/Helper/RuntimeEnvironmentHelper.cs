namespace SayehBanTools.Utilities.Helper;

/// <summary>
/// کمک‌رسان تشخیص محیط اجرا (Docker یا میزبان محلی) و تطبیق آدرس سرویس‌ها
/// </summary>
public static class RuntimeEnvironmentHelper
{
    /// <summary>
    /// آیا برنامه داخل کانتینر Docker اجرا می‌شود
    /// </summary>
    public static bool IsRunningInContainer =>
        string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// تطبیق نام هاست برای سرویس‌های زیرساختی (Elasticsearch / Redis) متناسب با محیط اجرا
    /// </summary>
    public static string ResolveServiceHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return host;

        var trimmed = host.Trim();
        if (IsRunningInContainer)
        {
            if (trimmed.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
            {
                return "host.docker.internal";
            }
        }
        else
        {
            if (trimmed.Equals("host.docker.internal", StringComparison.OrdinalIgnoreCase))
            {
                return "localhost";
            }
        }

        return trimmed;
    }

    /// <summary>
    /// تطبیق آدرس URL کامل (مانند Elasticsearch ServerUrl) متناسب با محیط اجرا
    /// </summary>
    public static string ResolveServiceUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            return url;

        var resolvedHost = ResolveServiceHost(uri.Host);
        if (string.Equals(resolvedHost, uri.Host, StringComparison.OrdinalIgnoreCase))
            return url;

        var builder = new UriBuilder(uri) { Host = resolvedHost };
        return builder.Uri.ToString().TrimEnd('/');
    }
}

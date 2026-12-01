using System.Reflection;
using System.Text.Json;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// نتیجه تشخیص منشأ خطا یا هشدار (از پکیج‌های سایه‌بان یا از پروژه میزبان)
/// </summary>
public sealed record DiagnosticOriginInfo(
    string ErrorOrigin,
    string? PackageName,
    string? DetectedModuleName)
{
    /// <summary>آیا خطا یا هشدار از درون پکیج‌های سایه‌بان رخ داده است</summary>
    public bool IsPackageOrigin => string.Equals(ErrorOrigin, "Package", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// تشخیص خودکار اینکه خطا/هشدار از پکیج‌های SayehBanTools / SayehBanTools.Framework بوده یا از کد پروژه میزبان
/// </summary>
public static class DiagnosticOriginClassifier
{
    private const string PackageNameCore = "SayehBanTools";
    private const string PackageNameFramework = "SayehBanTools.Framework";

    /// <summary>نسخه اسمبلی فعلی SayehBanTools</summary>
    public static string CurrentPackageVersion { get; } =
        typeof(DiagnosticOriginClassifier).Assembly.GetName().Version?.ToString() ?? "2.1.4";

    /// <summary>تشخیص منشأ خطا بر اساس استثنا، SourceContext و ModuleName</summary>
    public static DiagnosticOriginInfo Classify(
        Exception? exception,
        string? sourceContext,
        string? moduleName,
        string? explicitOrigin = null,
        string? explicitPackageName = null)
    {
        if (string.Equals(explicitOrigin, "Package", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(explicitPackageName))
        {
            var pkg = string.IsNullOrWhiteSpace(explicitPackageName) ? PackageNameCore : explicitPackageName.Trim();
            return new DiagnosticOriginInfo("Package", pkg, moduleName ?? sourceContext);
        }

        if (exception is not null)
        {
            for (var current = exception; current is not null; current = current.InnerException)
            {
                var declaringType = current.TargetSite?.DeclaringType;
                var asmName = declaringType?.Assembly.GetName().Name;
                if (IsPackageAssembly(asmName, declaringType?.FullName, out var detectedPkg))
                {
                    var mod = declaringType is not null && current.TargetSite is not null
                        ? $"{declaringType.Name}.{current.TargetSite.Name}"
                        : moduleName;
                    return new DiagnosticOriginInfo("Package", detectedPkg, mod);
                }
            }

            var stack = exception.StackTrace;
            if (!string.IsNullOrWhiteSpace(stack))
            {
                var lines = stack.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                foreach (var rawLine in lines)
                {
                    var line = rawLine.Trim();
                    if (line.Contains("SayehBanTools.Infrastructure.Diagnostics.DiagnosticsCaptureMiddleware", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (line.Contains("SayehBanTools.Framework.", StringComparison.OrdinalIgnoreCase))
                        return new DiagnosticOriginInfo("Package", PackageNameFramework, moduleName);

                    if (line.Contains("SayehBanTools.", StringComparison.OrdinalIgnoreCase))
                        return new DiagnosticOriginInfo("Package", PackageNameCore, moduleName);
                }
            }
        }

        if (IsPackageNamespace(sourceContext, out var ctxPkg))
            return new DiagnosticOriginInfo("Package", ctxPkg, moduleName ?? sourceContext);

        if (IsPackageNamespace(moduleName, out var modPkg))
            return new DiagnosticOriginInfo("Package", modPkg, moduleName);

        return new DiagnosticOriginInfo("HostProject", null, moduleName ?? sourceContext);
    }

    /// <summary>افزودن اطلاعات منشأ خطا به JSON ویژگی‌ها بدون از بین بردن فیلدهای قبلی</summary>
    public static string MergeOriginProperties(string? existingPropertiesJson, DiagnosticOriginInfo origin)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(existingPropertiesJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<string, object?>>(existingPropertiesJson);
                if (parsed is not null)
                {
                    foreach (var kv in parsed)
                    {
                        dict[kv.Key] = kv.Value;
                    }
                }
            }
            catch
            {
                dict["RawProperties"] = existingPropertiesJson;
            }
        }

        dict["ErrorOrigin"] = origin.ErrorOrigin;
        if (!string.IsNullOrWhiteSpace(origin.PackageName))
        {
            dict["PackageName"] = origin.PackageName;
            dict["PackageVersion"] = CurrentPackageVersion;
        }
        if (!string.IsNullOrWhiteSpace(origin.DetectedModuleName) && !dict.ContainsKey("DetectedModule"))
        {
            dict["DetectedModule"] = origin.DetectedModuleName;
        }

        return JsonSerializer.Serialize(dict);
    }

    /// <summary>افزودن برچسب منشأ پکیج به عنوان پیام در صورت وقوع خطا داخل پکیج</summary>
    public static string FormatTitleWithOrigin(string baseTitle, DiagnosticOriginInfo origin)
    {
        if (!origin.IsPackageOrigin || string.IsNullOrWhiteSpace(origin.PackageName))
            return baseTitle;

        var prefix = $"[Package: {origin.PackageName}]";
        return baseTitle.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? baseTitle
            : $"{prefix} {baseTitle}";
    }

    private static bool IsPackageAssembly(string? assemblyName, string? typeFullName, out string packageName)
    {
        if (!string.IsNullOrWhiteSpace(typeFullName) &&
            typeFullName.StartsWith("SayehBanTools.Infrastructure.Diagnostics.DiagnosticsCaptureMiddleware", StringComparison.OrdinalIgnoreCase))
        {
            packageName = string.Empty;
            return false;
        }

        if (string.Equals(assemblyName, PackageNameFramework, StringComparison.OrdinalIgnoreCase))
        {
            packageName = PackageNameFramework;
            return true;
        }

        if (string.Equals(assemblyName, PackageNameCore, StringComparison.OrdinalIgnoreCase))
        {
            packageName = PackageNameCore;
            return true;
        }

        packageName = string.Empty;
        return false;
    }

    private static bool IsPackageNamespace(string? value, out string packageName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            packageName = string.Empty;
            return false;
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith("SayehBanTools.Infrastructure.Diagnostics", StringComparison.OrdinalIgnoreCase))
        {
            packageName = string.Empty;
            return false;
        }

        if (trimmed.StartsWith(PackageNameFramework, StringComparison.OrdinalIgnoreCase))
        {
            packageName = PackageNameFramework;
            return true;
        }

        if (trimmed.StartsWith(PackageNameCore, StringComparison.OrdinalIgnoreCase))
        {
            packageName = PackageNameCore;
            return true;
        }

        packageName = string.Empty;
        return false;
    }
}

using SayehBanTools.Infrastructure.Diagnostics;
using SayehBanTools.Validations;

namespace SayehBanToolsTest.Infrastructure;

public class DiagnosticsOriginTests
{
    [Fact]
    public void Classify_ExceptionFromSayehBanTools_ReturnsPackageOrigin()
    {
        Exception? captured = null;
        try
        {
            HierarchyValidator.ValidateHierarchyPath("invalid-path");
        }
        catch (Exception ex)
        {
            captured = ex;
        }

        Assert.NotNull(captured);
        var origin = DiagnosticOriginClassifier.Classify(captured, null, null);
        Assert.True(origin.IsPackageOrigin);
        Assert.Equal("Package", origin.ErrorOrigin);
        Assert.Equal("SayehBanTools", origin.PackageName);
    }

    [Fact]
    public void Classify_ExceptionFromHostProject_ReturnsHostOrigin()
    {
        Exception? captured = null;
        try
        {
            throw new InvalidOperationException("Host error");
        }
        catch (Exception ex)
        {
            captured = ex;
        }

        var origin = DiagnosticOriginClassifier.Classify(captured, "API_Language.Controllers.LanguagesCodeController", "LanguagesCodeController");
        Assert.False(origin.IsPackageOrigin);
        Assert.Equal("HostProject", origin.ErrorOrigin);
        Assert.Null(origin.PackageName);
    }

    [Fact]
    public void PackageDiagnosticsBridge_ReportsWithPackageOriginAndCode()
    {
        var logs = new List<DiagnosticLogCaptureItem>();
        var serilogs = new List<SerilogIngestCaptureItem>();
        var reporter = new FakeReporter(logs, serilogs);

        PackageDiagnosticsBridge.RegisterReporter(reporter, new DiagnosticsClientOptions
        {
            ServiceName = "API_Language",
            DefaultLanguageCode = "fa"
        });

        try
        {
            PackageDiagnosticsBridge.ReportWarning("StringEncryptor", "DECRYPT_WARNING", "Test warning");
        }
        finally
        {
            PackageDiagnosticsBridge.UnregisterReporter(reporter);
        }

        Assert.Single(logs);
        Assert.Single(serilogs);
        Assert.Equal("SBTOOLS_PKG_DECRYPT_WARNING", logs[0].ErrorCode);
        Assert.Contains("SayehBanTools", logs[0].ModuleName);
        Assert.Contains("\"ErrorOrigin\":\"Package\"", logs[0].PropertiesJson);
    }

    private sealed class FakeReporter(
        List<DiagnosticLogCaptureItem> logs,
        List<SerilogIngestCaptureItem> serilogs) : IDiagnosticsReporter
    {
        public void CaptureDiagnosticLog(DiagnosticLogCaptureItem item) => logs.Add(item);
        public void CaptureSerilogEvent(SerilogIngestCaptureItem item) => serilogs.Add(item);
        public Task SeedDiagnosticCodesAsync(IEnumerable<DiagnosticCodeSeedItem> codes, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}

using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Text.Json;
using System.Threading.Channels;

namespace SayehBanTools.Infrastructure.Diagnostics;

/// <summary>
/// صف غیرمسدودکننده و ارسال‌کننده پس‌زمینه خطاها، هشدارها و لاگ‌های Serilog از طریق SignalR و APIGateway
/// </summary>
public interface IDiagnosticsReporter
{
    /// <summary>افزودن یک لاگ خطا/هشدار به صف ارسال دسته‌ای</summary>
    void CaptureDiagnosticLog(DiagnosticLogCaptureItem item);

    /// <summary>افزودن یک رویداد Serilog به صف ارسال دسته‌ای</summary>
    void CaptureSerilogEvent(SerilogIngestCaptureItem item);

    /// <summary>ثبت یا بروزرسانی کدهای خطا/هشدار استاندارد سرویس در کاتالوگ API_Diagnostics</summary>
    Task SeedDiagnosticCodesAsync(IEnumerable<DiagnosticCodeSeedItem> codes, CancellationToken cancellationToken = default);
}

/// <summary>
/// پیاده‌سازی صف Bounded + BackgroundService با اتصال زنده SignalR به APIGateway و fallback خودکار HTTP
/// </summary>
public sealed class DiagnosticsBackgroundDispatcher : BackgroundService, IDiagnosticsReporter
{
    /// <summary>نام کلاینت HTTP ثبت‌شده در DI</summary>
    public const string HttpClientName = "SayehBanDiagnosticsClient";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Channel<DiagnosticLogCaptureItem> _diagChannel;
    private readonly Channel<SerilogIngestCaptureItem> _serilogChannel;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly DiagnosticsClientOptions _options;
    private readonly IReadOnlyList<DiagnosticCodeSeedItem> _startupCodes;
    private readonly string _resolvedGatewayUrl;
    private readonly string _routePrefix;
    private readonly string _resolvedVersion;
    private readonly string _resolvedPlatform;
    private readonly string _resolvedEnvironment;
    private readonly SemaphoreSlim _hubLock = new(1, 1);
    private HubConnection? _hubConnection;
    private DateTime _nextReconnectAttemptUtc = DateTime.MinValue;

    /// <summary>سازنده سرویس صف و ارسال دسته‌ای پس‌زمینه از طریق SignalR و APIGateway</summary>
    public DiagnosticsBackgroundDispatcher(
        IHttpClientFactory httpClientFactory,
        IOptions<DiagnosticsClientOptions> options,
        IEnumerable<DiagnosticCodeSeedItem>? startupCodes = null)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _options = options?.Value ?? new DiagnosticsClientOptions();

        var entryName = Assembly.GetEntryAssembly()?.GetName().Name ?? "SayehBanService";
        if (string.IsNullOrWhiteSpace(_options.ServiceName)) _options.ServiceName = entryName;
        if (string.IsNullOrWhiteSpace(_options.ApplicationName)) _options.ApplicationName = _options.ServiceName;
        if (string.IsNullOrWhiteSpace(_options.ErrorCodePrefix))
        {
            _options.ErrorCodePrefix = _options.ServiceName
                .Replace("API_", "", StringComparison.OrdinalIgnoreCase)
                .Replace("-", "_")
                .ToUpperInvariant();
        }

        var providedCodes = startupCodes?.ToList();
        _startupCodes = providedCodes is { Count: > 0 }
            ? providedCodes
            : (_options.AutoSeedDiagnosticCodes
                ? DefaultDiagnosticCodesFactory.CreateStandardServiceCodes(
                    _options.ServiceName,
                    _options.ErrorCodePrefix,
                    _options.DefaultLanguageCode)
                : Array.Empty<DiagnosticCodeSeedItem>());

        var capacity = Math.Clamp(_options.MaxQueueCapacity, 100, 50000);
        var channelOpts = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        };

        _diagChannel = Channel.CreateBounded<DiagnosticLogCaptureItem>(channelOpts);
        _serilogChannel = Channel.CreateBounded<SerilogIngestCaptureItem>(channelOpts);

        _resolvedGatewayUrl = ResolveGatewayBaseUrl(_options);
        _routePrefix = (_options.DiagnosticsRoutePrefix ?? string.Empty).Trim().Trim('/');
        _resolvedVersion = !string.IsNullOrWhiteSpace(_options.AppVersion)
            ? _options.AppVersion!
            : Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "1.0.0";
        _resolvedPlatform = !string.IsNullOrWhiteSpace(_options.PlatformName)
            ? _options.PlatformName!
            : OperatingSystem.IsLinux() ? "Linux" : OperatingSystem.IsWindows() ? "Windows" : "Other";
        _resolvedEnvironment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";

        PackageDiagnosticsBridge.RegisterReporter(this, _options);
    }

    /// <inheritdoc />
    public void CaptureDiagnosticLog(DiagnosticLogCaptureItem item)
    {
        if (!_options.Enabled || item is null) return;

        EnrichDefaults(item);
        _diagChannel.Writer.TryWrite(item);
    }

    /// <inheritdoc />
    public void CaptureSerilogEvent(SerilogIngestCaptureItem item)
    {
        if (!_options.Enabled || item is null) return;

        if (string.IsNullOrWhiteSpace(item.ServiceName)) item.ServiceName = _options.ServiceName;
        item.ApplicationName ??= _options.ApplicationName;
        item.PlatformName ??= _resolvedPlatform;
        item.TechnologyName ??= _options.TechnologyName;
        item.ProgrammingLanguageName ??= _options.ProgrammingLanguageName;
        item.AppVersion ??= _resolvedVersion;
        item.EnvironmentName ??= _resolvedEnvironment;
        item.MachineName ??= Environment.MachineName;
        item.OccurredAt ??= DateTime.UtcNow;

        _serilogChannel.Writer.TryWrite(item);
    }

    /// <inheritdoc />
    public async Task SeedDiagnosticCodesAsync(
        IEnumerable<DiagnosticCodeSeedItem> codes,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled) return;

        var list = codes?.Where(c => !string.IsNullOrWhiteSpace(c.ErrorCode)).ToList();
        if (list is null || list.Count == 0) return;

        foreach (var item in list)
        {
            if (string.IsNullOrWhiteSpace(item.ServiceName)) item.ServiceName = _options.ServiceName;
            if (string.IsNullOrWhiteSpace(item.LanguageCode)) item.LanguageCode = _options.DefaultLanguageCode;
        }

        if (await TryInvokeHubAsync("SeedDiagnosticCodes", [list], cancellationToken))
        {
            return;
        }

        if (!_options.FallbackToHttpWhenSignalRDisconnected) return;

        try
        {
            var client = CreateClient();
            using var response = await client.PostAsJsonAsync(
                BuildGatewayPath("api/DiagnosticCodes/BulkMerge"),
                list,
                JsonOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                Console.Error.WriteLine($"[DiagnosticsClient] SeedDiagnosticCodes HTTP {(int)response.StatusCode}: {body}");
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[DiagnosticsClient] SeedDiagnosticCodes skipped: {ex.Message}");
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled) return;

        await EnsureSignalRConnectedAsync(stoppingToken);

        if (_options.AutoSeedDiagnosticCodes && _startupCodes.Count > 0)
        {
            await SeedDiagnosticCodesAsync(_startupCodes, stoppingToken);
        }

        var batchSize = Math.Clamp(_options.BatchSize, 1, 250);
        var flushInterval = TimeSpan.FromSeconds(Math.Clamp(_options.FlushIntervalSeconds, 1, 30));
        var diagBuffer = new List<DiagnosticLogCaptureItem>(batchSize);
        var serilogBuffer = new List<SerilogIngestCaptureItem>(batchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(flushInterval, stoppingToken);

                if (_options.UseSignalR &&
                    (_hubConnection is null || _hubConnection.State == HubConnectionState.Disconnected) &&
                    DateTime.UtcNow >= _nextReconnectAttemptUtc)
                {
                    await EnsureSignalRConnectedAsync(stoppingToken);
                }

                while (diagBuffer.Count < batchSize && _diagChannel.Reader.TryRead(out var dItem))
                {
                    diagBuffer.Add(dItem);
                }
                while (serilogBuffer.Count < batchSize && _serilogChannel.Reader.TryRead(out var sItem))
                {
                    serilogBuffer.Add(sItem);
                }

                if (diagBuffer.Count > 0)
                {
                    await SendDiagnosticLogsBatchAsync(diagBuffer, stoppingToken);
                    diagBuffer.Clear();
                }

                if (serilogBuffer.Count > 0)
                {
                    await SendSerilogBatchAsync(serilogBuffer, stoppingToken);
                    serilogBuffer.Clear();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[DiagnosticsClient] Flush loop warning: {ex.Message}");
                diagBuffer.Clear();
                serilogBuffer.Clear();
            }
        }

        while (_diagChannel.Reader.TryRead(out var dItem)) diagBuffer.Add(dItem);
        while (_serilogChannel.Reader.TryRead(out var sItem)) serilogBuffer.Add(sItem);

        using var shutdownCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        if (diagBuffer.Count > 0) await SendDiagnosticLogsBatchAsync(diagBuffer, shutdownCts.Token);
        if (serilogBuffer.Count > 0) await SendSerilogBatchAsync(serilogBuffer, shutdownCts.Token);

        await DisposeHubAsync();
        PackageDiagnosticsBridge.UnregisterReporter(this);
    }

    private async Task EnsureSignalRConnectedAsync(CancellationToken cancellationToken)
    {
        if (!_options.UseSignalR) return;

        await _hubLock.WaitAsync(cancellationToken);
        try
        {
            if (_hubConnection is { State: HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting })
            {
                return;
            }

            if (_hubConnection is null)
            {
                var hubUrl = $"{_resolvedGatewayUrl}/{BuildGatewayPath("hubs/diagnostics")}";
                _hubConnection = new HubConnectionBuilder()
                    .WithUrl(hubUrl)
                    .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)])
                    .Build();

                _hubConnection.Reconnected += async _ =>
                {
                    try
                    {
                        if (_hubConnection is not null && !string.IsNullOrWhiteSpace(_options.ServiceName))
                        {
                            await _hubConnection.InvokeAsync("JoinGroup", $"service:{_options.ServiceName}");
                        }
                    }
                    catch
                    {
                        // ignore join group retry errors
                    }
                };
            }

            await _hubConnection.StartAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(_options.ServiceName))
            {
                await _hubConnection.InvokeAsync("JoinGroup", $"service:{_options.ServiceName}", cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _nextReconnectAttemptUtc = DateTime.UtcNow.AddSeconds(10);
            Console.Error.WriteLine($"[DiagnosticsClient] SignalR connect to APIGateway deferred: {ex.Message}");
        }
        finally
        {
            _hubLock.Release();
        }
    }

    private async Task<bool> TryInvokeHubAsync(
        string methodName,
        object?[] args,
        CancellationToken cancellationToken)
    {
        if (!_options.UseSignalR || _hubConnection is not { State: HubConnectionState.Connected })
        {
            return false;
        }

        try
        {
            await _hubConnection.InvokeCoreAsync(methodName, args, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[DiagnosticsClient] SignalR invoke '{methodName}' failed: {ex.Message}");
            return false;
        }
    }

    private async Task DisposeHubAsync()
    {
        if (_hubConnection is null) return;
        try
        {
            await _hubConnection.StopAsync();
            await _hubConnection.DisposeAsync();
        }
        catch
        {
            // ignore shutdown disposal errors
        }
        finally
        {
            _hubConnection = null;
        }
    }

    private async Task SendDiagnosticLogsBatchAsync(
        List<DiagnosticLogCaptureItem> batch,
        CancellationToken cancellationToken)
    {
        if (await TryInvokeHubAsync("ReportDiagnosticLogsBulk", [batch], cancellationToken))
        {
            return;
        }

        if (!_options.FallbackToHttpWhenSignalRDisconnected) return;

        try
        {
            var client = CreateClient();
            using var response = await client.PostAsJsonAsync(
                BuildGatewayPath("api/DiagnosticLogs/BulkMerge?returnAffectedRows=false"),
                batch,
                JsonOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                Console.Error.WriteLine($"[DiagnosticsClient] Gateway DiagnosticLogs/BulkMerge HTTP {(int)response.StatusCode}: {body}");
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[DiagnosticsClient] Gateway DiagnosticLogs/BulkMerge failed: {ex.Message}");
        }
    }

    private async Task SendSerilogBatchAsync(
        List<SerilogIngestCaptureItem> batch,
        CancellationToken cancellationToken)
    {
        if (await TryInvokeHubAsync("IngestSerilogBulk", [batch, _options.ForwardSerilogToDiagnosticLogs], cancellationToken))
        {
            return;
        }

        if (!_options.FallbackToHttpWhenSignalRDisconnected) return;

        try
        {
            var client = CreateClient();
            var forward = _options.ForwardSerilogToDiagnosticLogs ? "true" : "false";
            using var response = await client.PostAsJsonAsync(
                BuildGatewayPath($"api/SerilogLogs/IngestBulk?forwardToDiagnosticLogs={forward}&returnResolvedContext=false"),
                batch,
                JsonOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                Console.Error.WriteLine($"[DiagnosticsClient] Gateway SerilogLogs/IngestBulk HTTP {(int)response.StatusCode}: {body}");
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[DiagnosticsClient] Gateway SerilogLogs/IngestBulk failed: {ex.Message}");
        }
    }

    private HttpClient CreateClient()
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        if (client.BaseAddress is null)
        {
            client.BaseAddress = new Uri(_resolvedGatewayUrl + "/");
        }
        return client;
    }

    private string BuildGatewayPath(string relativePath)
    {
        var cleanRel = relativePath.TrimStart('/');
        return string.IsNullOrEmpty(_routePrefix) ? cleanRel : $"{_routePrefix}/{cleanRel}";
    }

    private void EnrichDefaults(DiagnosticLogCaptureItem item)
    {
        if (string.IsNullOrWhiteSpace(item.ServiceName)) item.ServiceName = _options.ServiceName;
        if (string.IsNullOrWhiteSpace(item.LanguageCode)) item.LanguageCode = _options.DefaultLanguageCode;
        item.ApplicationName ??= _options.ApplicationName;
        item.PlatformName ??= _resolvedPlatform;
        item.TechnologyName ??= _options.TechnologyName;
        item.ProgrammingLanguageName ??= _options.ProgrammingLanguageName;
        item.AppVersion ??= _resolvedVersion;
        item.EnvironmentName ??= _resolvedEnvironment;
        item.MachineName ??= Environment.MachineName;
        item.OccurredAt ??= DateTime.UtcNow;
        item.IsDeletable ??= item.ImportanceLevel <= (byte)DiagnosticImportanceLevel.Medium;
    }

    internal static string ResolveGatewayBaseUrl(DiagnosticsClientOptions options)
    {
        var envOverride = Environment.GetEnvironmentVariable("DIAGNOSTICS_GATEWAY_URL")
            ?? Environment.GetEnvironmentVariable("GATEWAY_URL");
        if (!string.IsNullOrWhiteSpace(envOverride))
        {
            return envOverride.Trim().TrimEnd('/');
        }

        var isContainer = string.Equals(
            Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        if (!isContainer &&
            Uri.TryCreate(options.GatewayBaseUrl, UriKind.Absolute, out var uri) &&
            (uri.Host.Equals("api_gateway", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.Equals("api_diagnostics", StringComparison.OrdinalIgnoreCase)) &&
            !string.IsNullOrWhiteSpace(options.LocalGatewayFallbackUrl))
        {
            return options.LocalGatewayFallbackUrl.Trim().TrimEnd('/');
        }

        return options.GatewayBaseUrl.Trim().TrimEnd('/');
    }
}

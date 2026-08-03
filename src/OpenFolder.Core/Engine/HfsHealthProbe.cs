using System.Diagnostics;
using System.Text.RegularExpressions;

namespace OpenFolder.Core.Engine;

public sealed record HfsHealthResult(bool IsHealthy, string? ErrorCode)
{
    public static HfsHealthResult Healthy { get; } = new(true, null);

    public static HfsHealthResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new HfsHealthResult(false, errorCode);
    }
}

public sealed partial class HfsHealthProbe : IDisposable
{
    private readonly HttpClient client;
    private readonly bool ownsClient;

    public HfsHealthProbe(HttpClient? client = null)
    {
        if (client is null)
        {
            this.client = new HttpClient(new SocketsHttpHandler
            {
                UseProxy = false,
                AllowAutoRedirect = false,
            });
            ownsClient = true;
        }
        else
        {
            this.client = client;
        }
    }

    public async Task<HfsHealthResult> ProbeAsync(
        Uri address,
        string expectedVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedVersion);
        if (!address.IsAbsoluteUri ||
            !string.Equals(address.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            return HfsHealthResult.Failure(EngineFailureCode.Incompatible);
        }

        var rootAddress = new UriBuilder(address)
        {
            Path = "/",
            Query = "",
            Fragment = "",
        }.Uri;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, rootAddress);
            using HttpResponseMessage response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return HfsHealthResult.Failure(EngineFailureCode.Incompatible);
            }

            string server = response.Headers.TryGetValues("Server", out IEnumerable<string>? values)
                ? string.Join(" ", values)
                : "";
            string expected = Regex.Escape(expectedVersion);
            return Regex.IsMatch(
                server,
                $@"(?:^|\s)HFS(?:/|\s)+{expected}(?:\s|$)",
                RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)
                ? HfsHealthResult.Healthy
                : HfsHealthResult.Failure(EngineFailureCode.Incompatible);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TaskCanceledException)
        {
            return HfsHealthResult.Failure(EngineFailureCode.StartTimeout);
        }
    }

    public async Task<HfsHealthResult> WaitUntilReadyAsync(
        Uri address,
        string expectedVersion,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            using var attemptSource = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            attemptSource.CancelAfter(TimeSpan.FromMilliseconds(500));
            HfsHealthResult result = await ProbeAsync(
                address,
                expectedVersion,
                attemptSource.Token);
            if (result.IsHealthy || result.ErrorCode == EngineFailureCode.Incompatible)
            {
                return result;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }

        return HfsHealthResult.Failure(EngineFailureCode.StartTimeout);
    }

    public void Dispose()
    {
        if (ownsClient)
        {
            client.Dispose();
        }
    }
}

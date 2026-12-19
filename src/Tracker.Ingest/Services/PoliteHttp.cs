using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tracker.Ingest.Services;

/// <summary>
/// HTTP GET with a per-host minimum delay between requests, an identifying User-Agent,
/// retry with back-off on 429/5xx, and an optional on-disk cache for immutable resources.
/// </summary>
public class PoliteHttp(HttpClient http, IOptions<IngestOptions> options, ILogger<PoliteHttp> logger)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> HostLocks = new();
    private static readonly ConcurrentDictionary<string, DateTime> LastRequest = new();
    private readonly IngestOptions _options = options.Value;

    /// <returns>The body, or null if the server answered 404.</returns>
    public async Task<string?> GetStringAsync(Uri url, bool cache, CancellationToken ct)
    {
        var cachePath = cache ? CachePath(url) : null;
        if (cachePath is not null && File.Exists(cachePath))
            return await File.ReadAllTextAsync(cachePath, ct);

        for (var attempt = 1; ; attempt++)
        {
            using var response = await SendAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;

            if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && attempt < 4)
            {
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5 * attempt * attempt);
                logger.LogWarning("{Status} from {Url}; retrying in {Wait}", (int)response.StatusCode, url, wait);
                await Task.Delay(wait, ct);
                continue;
            }

            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadAsStringAsync(ct);
            if (cachePath is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                var tmp = cachePath + ".tmp";
                await File.WriteAllTextAsync(tmp, body, ct);
                File.Move(tmp, cachePath, overwrite: true);
            }
            return body;
        }
    }

    private async Task<HttpResponseMessage> SendAsync(Uri url, CancellationToken ct)
    {
        var gate = HostLocks.GetOrAdd(url.Host, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (LastRequest.TryGetValue(url.Host, out var last))
            {
                var wait = last.AddMilliseconds(_options.RequestDelayMs) - DateTime.UtcNow;
                if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
            }
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd(_options.UserAgent);
            logger.LogDebug("GET {Url}", url);
            return await http.SendAsync(request, ct);
        }
        finally
        {
            LastRequest[url.Host] = DateTime.UtcNow;
            gate.Release();
        }
    }

    private string CachePath(Uri url)
    {
        var safe = new string(url.AbsolutePath.Trim('/').Select(c => char.IsLetterOrDigit(c) || c is '-' or '.' ? c : '_').ToArray());
        if (safe.Length > 120) safe = safe[..120];
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url.AbsoluteUri)))[..12];
        return Path.Combine(_options.CacheDirectory, url.Host, $"{safe}-{hash}");
    }
}

using System.Net;
using System.Text.RegularExpressions;
using PrivacyCheck.Application.Interfaces;

namespace PrivacyCheck.Infrastructure.Crawler;

public class HttpCrawlerService : ICrawlerService
{
    private static readonly Regex LinkRegex = new("<a[^>]+href=[\"'](?<u>[^\"'#>]+)[\"']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUrlSafetyValidator _validator;

    public HttpCrawlerService(IHttpClientFactory httpClientFactory, IUrlSafetyValidator validator)
    {
        _httpClientFactory = httpClientFactory;
        _validator = validator;
    }

    public async Task<CrawlResult> DiscoverPagesAsync(string startUrl, int maxPages = 50, int maxDepth = 3, CancellationToken cancellationToken = default)
    {
        var pages = new List<CrawlPage>();
        var notes = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string url, int depth)>();
        queue.Enqueue((startUrl, 0));
        var startUri = new Uri(startUrl);
        var startHost = startUri.Host.ToLowerInvariant();
        var disallow = await LoadRobotsDisallowAsync(startUri, cancellationToken);

        while (queue.Count > 0 && pages.Count < maxPages)
        {
            var (url, depth) = queue.Dequeue();
            var normalized = Normalize(url);
            if (!seen.Add(normalized)) continue;
            if (depth > maxDepth) continue;
            if (IsDisallowed(new Uri(normalized), disallow)) { notes.Add($"Bloqueado por robots.txt: {normalized}"); continue; }

            try { await _validator.EnsureAllowedAsync(normalized, cancellationToken); }
            catch (Exception ex) { notes.Add($"URL ignorada ({normalized}): {ex.Message}"); continue; }

            pages.Add(new CrawlPage(url, normalized, depth));
            if (depth == maxDepth) continue;

            try
            {
                var client = _httpClientFactory.CreateClient("scanner");
                using var resp = await client.GetAsync(normalized, cancellationToken);
                var contentType = resp.Content.Headers.ContentType?.MediaType;
                if (contentType is not null && !contentType.Contains("html", StringComparison.OrdinalIgnoreCase)) continue;
                var html = await resp.Content.ReadAsStringAsync(cancellationToken);
                foreach (Match m in LinkRegex.Matches(html))
                {
                    if (pages.Count + queue.Count >= maxPages * 4) break;
                    var href = WebUtility.HtmlDecode(m.Groups["u"].Value.Trim());
                    if (string.IsNullOrWhiteSpace(href)) continue;
                    if (href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) || href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Uri.TryCreate(new Uri(normalized), href, out var abs)) continue;
                    if (abs.Scheme != Uri.UriSchemeHttp && abs.Scheme != Uri.UriSchemeHttps) continue;
                    var host = abs.Host.ToLowerInvariant();
                    if (host != startHost && !host.EndsWith("." + startHost)) continue;
                    var next = Normalize(abs.ToString());
                    if (!seen.Contains(next)) queue.Enqueue((next, depth + 1));
                }
            }
            catch { }
        }

        return new CrawlResult(pages.Take(maxPages).ToList(), notes);
    }

    private async Task<List<string>> LoadRobotsDisallowAsync(Uri startUri, CancellationToken ct)
    {
        var result = new List<string>();
        try
        {
            var robotsUri = new UriBuilder(startUri.Scheme, startUri.Host, startUri.Port, "/robots.txt").Uri;
            await _validator.EnsureAllowedAsync(robotsUri.ToString(), ct);
            var client = _httpClientFactory.CreateClient("scanner");
            using var resp = await client.GetAsync(robotsUri, ct);
            if (!resp.IsSuccessStatusCode) return result;
            var text = await resp.Content.ReadAsStringAsync(ct);
            var applies = false;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;
                var parts = line.Split(':', 2);
                if (parts.Length != 2) continue;
                var key = parts[0].Trim().ToLowerInvariant();
                var value = parts[1].Trim();
                if (key == "user-agent")
                {
                    applies = value == "*" || value.Equals("privacycheck", StringComparison.OrdinalIgnoreCase);
                }
                else if (key == "disallow" && applies && !string.IsNullOrWhiteSpace(value))
                {
                    result.Add(value);
                }
                else if (key == "user-agent" && parts[1].Trim() != "*" && !parts[1].Trim().Equals("privacycheck", StringComparison.OrdinalIgnoreCase))
                {
                    // keep applies as-is only for matching groups; simple parser reset when another UA appears
                }
            }
        }
        catch { }
        return result;
    }

    private static bool IsDisallowed(Uri uri, List<string> disallow)
    {
        var path = uri.PathAndQuery;
        foreach (var rule in disallow)
        {
            if (rule == "/") return true;
            if (path.StartsWith(rule, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static string Normalize(string url)
    {
        var uri = new Uri(url);
        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        if (string.IsNullOrWhiteSpace(builder.Path)) builder.Path = "/";
        return builder.Uri.ToString();
    }
}

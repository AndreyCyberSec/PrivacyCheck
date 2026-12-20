using System.Net;
using System.Text.RegularExpressions;
using PrivacyCheck.Application.Interfaces;

namespace PrivacyCheck.Infrastructure.Crawler;

public class HttpPageScanner : IPageScanner
{
    private static readonly Regex LinkRegex = new("<a[^>]+href=[\"'](?<u>[^\"'#>]+)[\"'][^>]*>(?<t>.*?)</a>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex FormInputRegex = new("<(input|textarea|select)[^>]*(name|id|type)=[\"']?(?<n>[^\"'\\s>]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ScriptSrcRegex = new("<script[^>]+src=[\"'](?<u>[^\"']+)[\"']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex IframeSrcRegex = new("<iframe[^>]+src=[\"'](?<u>[^\"']+)[\"']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUrlSafetyValidator _validator;

    public HttpPageScanner(IHttpClientFactory httpClientFactory, IUrlSafetyValidator validator)
    {
        _httpClientFactory = httpClientFactory;
        _validator = validator;
    }

    public async Task<ScannedPageResult> ScanAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            await _validator.EnsureAllowedAsync(url, cancellationToken);
            var client = _httpClientFactory.CreateClient("scanner");
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("PrivacyCheck/1.0 (+https://localhost)");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url;
            await _validator.EnsureAllowedAsync(finalUrl, cancellationToken);

            var contentType = response.Content.Headers.ContentType?.MediaType;
            var body = string.Empty;
            if (contentType is null || contentType.Contains("html", StringComparison.OrdinalIgnoreCase) || contentType.Contains("text", StringComparison.OrdinalIgnoreCase))
            {
                var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                body = System.Text.Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 1024 * 512));
            }

            var baseUri = new Uri(finalUrl);
            var privacyLinks = ExtractPrivacyLinks(body, baseUri);
            var formFields = ExtractFormFields(body);
            var thirdParties = ExtractThirdParties(body, baseUri, response);
            var cookies = ExtractCookies(response, baseUri);

            return new ScannedPageResult(url, finalUrl, (int)response.StatusCode, contentType, privacyLinks, formFields, cookies, thirdParties, string.Equals(baseUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase), null);
        }
        catch (Exception ex)
        {
            return new ScannedPageResult(url, url, null, null, [], [], [], [], url.StartsWith("https://", StringComparison.OrdinalIgnoreCase), ex.Message);
        }
    }

    private static IReadOnlyList<string> ExtractPrivacyLinks(string html, Uri baseUri)
    {
        var result = new List<string>();
        foreach (Match m in LinkRegex.Matches(html))
        {
            var href = WebUtility.HtmlDecode(m.Groups["u"].Value.Trim());
            var text = StripTags(m.Groups["t"].Value);
            var hay = (href + " " + text).ToLowerInvariant();
            if (!(hay.Contains("privac") || hay.Contains("lgpd") || hay.Contains("cookie") || hay.Contains("termo") || hay.Contains("dados"))) continue;
            if (Uri.TryCreate(baseUri, href, out var abs) && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
                result.Add(abs.ToString());
        }
        return result.Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToList();
    }

    private static IReadOnlyList<string> ExtractFormFields(string html)
    {
        var names = new List<string>();
        foreach (Match m in FormInputRegex.Matches(html))
        {
            var name = m.Groups["n"].Value.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(name) || name is "submit" or "button" or "hidden" or "image" or "reset") continue;
            names.Add(name);
        }
        return names.Distinct().Take(50).ToList();
    }

    private static IReadOnlyList<ScannedThirdParty> ExtractThirdParties(string html, Uri baseUri, HttpResponseMessage response)
    {
        var list = new List<ScannedThirdParty>();
        void Add(string? rawUrl, string method)
        {
            if (string.IsNullOrWhiteSpace(rawUrl)) return;
            if (!Uri.TryCreate(baseUri, rawUrl, out var abs)) return;
            if (string.Equals(abs.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)) return;
            if (abs.Host.EndsWith("." + baseUri.Host, StringComparison.OrdinalIgnoreCase)) return;
            list.Add(new ScannedThirdParty(abs.Host.ToLowerInvariant(), Classify(abs.Host.ToLowerInvariant()), method));
        }
        foreach (Match m in ScriptSrcRegex.Matches(html)) Add(WebUtility.HtmlDecode(m.Groups["u"].Value), "Script");
        foreach (Match m in IframeSrcRegex.Matches(html)) Add(WebUtility.HtmlDecode(m.Groups["u"].Value), "Iframe");
        foreach (Match m in LinkRegex.Matches(html)) Add(WebUtility.HtmlDecode(m.Groups["u"].Value), "ExternalLink");
        return list.GroupBy(x => x.Domain + "|" + x.Method).Select(g => g.First()).Take(50).ToList();
    }

    private static IReadOnlyList<ScannedCookie> ExtractCookies(HttpResponseMessage response, Uri baseUri)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values)) return [];
        var cookies = new List<ScannedCookie>();
        foreach (var raw in values)
        {
            var parts = raw.Split(';');
            if (parts.Length == 0) continue;
            var nv = parts[0].Split('=', 2);
            var name = nv[0].Trim();
            if (string.IsNullOrWhiteSpace(name)) continue;
            string? domain = null; string? path = null; bool secure = false; bool httpOnly = false; string? sameSite = null;
            foreach (var p in parts.Skip(1))
            {
                var kv = p.Split('=', 2);
                var k = kv[0].Trim().ToLowerInvariant();
                var v = kv.Length > 1 ? kv[1].Trim() : null;
                switch (k)
                {
                    case "domain": domain = v?.TrimStart('.'); break;
                    case "path": path = v; break;
                    case "secure": secure = true; break;
                    case "httponly": httpOnly = true; break;
                    case "samesite": sameSite = v; break;
                }
            }
            cookies.Add(new ScannedCookie(name, domain ?? baseUri.Host, path, secure, httpOnly, sameSite));
        }
        return cookies.Take(50).ToList();
    }

    private static string Classify(string host)
    {
        var h = host.ToLowerInvariant();
        if (h.Contains("google-analytics") || h.Contains("gtag") || h.Contains("analytics") || h.Contains("hotjar") || h.Contains("clarity")) return "Analytics";
        if (h.Contains("doubleclick") || h.Contains("ads") || h.Contains("adservice") || h.Contains("facebook.net") || h.Contains("pixel")) return "Advertising";
        if (h.Contains("googletagmanager") || h.Contains("tagmanager")) return "TagManager";
        if (h.Contains("font") || h.Contains("gstatic")) return "Fonts";
        if (h.Contains("cloudflare") || h.Contains("akamai") || h.Contains("cdn")) return "Infrastructure";
        if (h.Contains("recaptcha") || h.Contains("hcaptcha")) return "Captcha";
        if (h.Contains("youtube") || h.Contains("vimeo")) return "Media";
        if (h.Contains("facebook.com") || h.Contains("twitter") || h.Contains("instagram") || h.Contains("linkedin")) return "SocialMedia";
        if (h.Contains("stripe") || h.Contains("paypal")) return "Payment";
        return "Unknown";
    }

    private static string StripTags(string html) => Regex.Replace(html, "<.*?>", " ").Trim();
}

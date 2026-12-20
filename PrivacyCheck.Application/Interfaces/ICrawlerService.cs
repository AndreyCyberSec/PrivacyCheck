namespace PrivacyCheck.Application.Interfaces;

public record CrawlPage(string Url, string NormalizedUrl, int Depth);
public record CrawlResult(IReadOnlyList<CrawlPage> Pages, IReadOnlyList<string> Notes);
public interface ICrawlerService
{
    Task<CrawlResult> DiscoverPagesAsync(string startUrl, int maxPages = 50, int maxDepth = 3, CancellationToken cancellationToken = default);
}

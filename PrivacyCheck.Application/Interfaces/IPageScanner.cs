namespace PrivacyCheck.Application.Interfaces;

public record ScannedPageResult(
    string Url,
    string FinalUrl,
    int? HttpStatusCode,
    string? ContentType,
    IReadOnlyList<string> PrivacyPolicyLinks,
    IReadOnlyList<string> FormFields,
    IReadOnlyList<ScannedCookie> Cookies,
    IReadOnlyList<ScannedThirdParty> ThirdParties,
    bool HasHttps,
    string? Error);

public record ScannedCookie(string Name, string? Domain, string? Path, bool Secure, bool HttpOnly, string? SameSite);
public record ScannedThirdParty(string Domain, string Type, string Method);

public interface IPageScanner
{
    Task<ScannedPageResult> ScanAsync(string url, CancellationToken cancellationToken = default);
}

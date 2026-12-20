namespace PrivacyCheck.Application.DTOs;

public record EvidenceResponse(string Type, string? SourceUrl, string Content, string? Description, DateTime CollectedAt);
public record FindingResponse(string Code, string Category, string Title, string Description, string Status, DateTime CreatedAt, IReadOnlyList<EvidenceResponse> Evidences);
public record CookieResponse(string Name, string? Domain, string? Path, bool IsSecure, bool IsHttpOnly, string SameSite, bool IsSessionCookie, DateTime ObservedAt);
public record ThirdPartyResponse(string Domain, string Type, string Method, DateTime ObservedAt);
public record PageResponse(string Url, string NormalizedUrl, int? HttpStatusCode, string? ContentType, int Depth, string Status, DateTimeOffset DiscoveredAt, DateTimeOffset? AnalyzedAt, string? FailureReason);

public record AnalysisReportResponse(
    Guid AnalysisId,
    string TargetUrl,
    string NormalizedDomain,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? ExpiresAt,
    IReadOnlyList<PageResponse> Pages,
    IReadOnlyList<FindingResponse> Findings,
    IReadOnlyList<CookieResponse> Cookies,
    IReadOnlyList<ThirdPartyResponse> ThirdParties);

using PrivacyCheck.Application.DTOs;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;

namespace PrivacyCheck.Application.Services;

public class ReportService : IReportService
{
    private readonly IAnalysisRepository _repo;

    public ReportService(IAnalysisRepository repo)
    {
        _repo = repo;
    }

    public async Task<AnalysisReportResponse?> GetReportByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessCode)) return null;
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(accessCode.Trim().ToUpperInvariant())));
        var analysis = await _repo.GetByAccessCodeHashAsync(hash, cancellationToken);
        return analysis is null ? null : await MapAsync(analysis, cancellationToken);
    }

    public async Task<AnalysisReportResponse?> GetReportByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var analysis = await _repo.GetByIdAsync(id, cancellationToken);
        return analysis is null ? null : await MapAsync(analysis, cancellationToken);
    }

    private async Task<AnalysisReportResponse> MapAsync(Analysis analysis, CancellationToken ct)
    {
        var attempt = await _repo.GetCurrentAttemptAsync(analysis.IdAnalysis, ct);
        if (attempt is null)
            return new AnalysisReportResponse(analysis.IdAnalysis, analysis.TargetUrl, analysis.NormalizedDomain, analysis.Status.ToString(), analysis.CreatedAt, analysis.CompletedAt, analysis.ExpiresAt, [], [], [], []);

        var pages = await _repo.GetPagesByAttemptIdAsync(attempt.IdAnalysisAttempt, ct);
        var findings = await _repo.GetFindingsByAttemptIdAsync(attempt.IdAnalysisAttempt, ct);
        var evidences = await _repo.GetEvidencesByFindingIdsAsync(findings.Select(f => f.IdFinding), ct);
        var cookies = await _repo.GetCookiesByPageIdsAsync(pages.Select(p => p.IdAnalyzedPage), ct);
        var thirdParties = await _repo.GetThirdPartiesByPageIdsAsync(pages.Select(p => p.IdAnalyzedPage), ct);
        var evidencesByFinding = evidences.GroupBy(e => e.FindingId).ToDictionary(g => g.Key, g => (IReadOnlyList<EvidenceResponse>)g.Select(e => new EvidenceResponse(e.Type.ToString(), e.SourceUrl, Truncate(e.Content, 500), e.Description, e.CollectedAt)).ToList());

        return new AnalysisReportResponse(
            analysis.IdAnalysis,
            analysis.TargetUrl,
            analysis.NormalizedDomain,
            analysis.Status.ToString(),
            analysis.CreatedAt,
            analysis.CompletedAt,
            analysis.ExpiresAt,
            pages.Select(p => new PageResponse(p.Url, p.NormalizedUrl, p.HttpStatusCode, p.ContentType, p.Depth, p.Status.ToString(), p.DiscoveredAt, p.AnalyzedAt, p.FailureReason)).ToList(),
            findings.Select(f => new FindingResponse(f.Code.ToString(), f.Category.ToString(), f.Title, f.Description, f.Status.ToString(), f.CreatedAt, evidencesByFinding.TryGetValue(f.IdFinding, out var ev) ? ev : [])).ToList(),
            cookies.Select(c => new CookieResponse(c.Name, c.Domain, c.Path, c.IsSecure, c.IsHttpOnly, c.SameSite.ToString(), c.IsSessionCookie, c.ObservedAt)).ToList(),
            thirdParties.Select(t => new ThirdPartyResponse(t.Domain, t.Type.ToString(), t.Method.ToString(), t.ObservedAt)).ToList());
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max] + "...";
}

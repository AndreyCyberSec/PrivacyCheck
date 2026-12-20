using Microsoft.EntityFrameworkCore;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;
using PrivacyCheck.Infrastructure.Persistence.Context;

namespace PrivacyCheck.Infrastructure.Repositories;

public class AnalysisRepository : IAnalysisRepository
{
    private readonly PrivacyCheckDbContext _db;

    public AnalysisRepository(PrivacyCheckDbContext db)
    {
        _db = db;
    }

    public Task<Analysis?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Analyses.FirstOrDefaultAsync(a => a.IdAnalysis == id, cancellationToken);

    public Task<Analysis?> GetByAccessCodeHashAsync(string accessCodeHash, CancellationToken cancellationToken = default) =>
        _db.Analyses.FirstOrDefaultAsync(a => a.AccessCodeHash == accessCodeHash, cancellationToken);

    public Task<AnalysisAttempt?> GetAttemptByIdAsync(Guid attemptId, CancellationToken cancellationToken = default) =>
        _db.AnalysisAttempts.FirstOrDefaultAsync(a => a.IdAnalysisAttempt == attemptId, cancellationToken);

    public async Task<IReadOnlyList<AnalysisAttempt>> GetAttemptsByAnalysisIdAsync(Guid analysisId, CancellationToken cancellationToken = default) =>
        await _db.AnalysisAttempts.Where(a => a.AnalysisId == analysisId).OrderBy(a => a.AttemptNumber).ToListAsync(cancellationToken);

    public Task<AnalysisAttempt?> GetCurrentAttemptAsync(Guid analysisId, CancellationToken cancellationToken = default) =>
        _db.AnalysisAttempts.Where(a => a.AnalysisId == analysisId).OrderByDescending(a => a.AttemptNumber).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AnalysisStep>> GetStepsByAttemptIdsAsync(IEnumerable<Guid> attemptIds, CancellationToken cancellationToken = default)
    {
        var ids = attemptIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<AnalysisStep>();
        return await _db.AnalysisSteps.Where(s => ids.Contains(s.AnalysisAttemptId)).OrderBy(s => s.Order).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AnalyzedPage>> GetPagesByAttemptIdAsync(Guid attemptId, CancellationToken cancellationToken = default) =>
        await _db.AnalyzedPages.Where(p => p.AnalysisAttemptId == attemptId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Finding>> GetFindingsByAttemptIdAsync(Guid attemptId, CancellationToken cancellationToken = default) =>
        await _db.Findings.Where(f => f.AnalysisAttemptId == attemptId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Evidence>> GetEvidencesByFindingIdsAsync(IEnumerable<Guid> findingIds, CancellationToken cancellationToken = default)
    {
        var ids = findingIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<Evidence>();
        return await _db.Evidences.Where(e => ids.Contains(e.FindingId)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CookieObservation>> GetCookiesByPageIdsAsync(IEnumerable<Guid> pageIds, CancellationToken cancellationToken = default)
    {
        var ids = pageIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<CookieObservation>();
        return await _db.CookieObservations.Where(c => ids.Contains(c.AnalyzedPageId)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ThirdPartyObservation>> GetThirdPartiesByPageIdsAsync(IEnumerable<Guid> pageIds, CancellationToken cancellationToken = default)
    {
        var ids = pageIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<ThirdPartyObservation>();
        return await _db.ThirdPartyObservations.Where(t => ids.Contains(t.AnalyzedPageId)).ToListAsync(cancellationToken);
    }

    public Task<AnalysisAttempt?> GetOldestPendingAttemptAsync(CancellationToken cancellationToken = default) =>
        _db.AnalysisAttempts
            .Where(a => a.Status == AnalysisStatus.Pending)
            .OrderBy(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasCancellationRequestedAsync(Guid analysisId, CancellationToken cancellationToken = default) =>
        _db.Analyses.Where(a => a.IdAnalysis == analysisId).Select(a => a.CancellationRequestedAt != null).FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(Analysis analysis, CancellationToken cancellationToken = default) =>
        await _db.Analyses.AddAsync(analysis, cancellationToken);

    public async Task AddAttemptAsync(AnalysisAttempt attempt, CancellationToken cancellationToken = default) =>
        await _db.AnalysisAttempts.AddAsync(attempt, cancellationToken);

    public async Task AddStepsAsync(IEnumerable<AnalysisStep> steps, CancellationToken cancellationToken = default) =>
        await _db.AnalysisSteps.AddRangeAsync(steps, cancellationToken);

    public async Task AddAnalyzedPageAsync(AnalyzedPage page, CancellationToken cancellationToken = default) =>
        await _db.AnalyzedPages.AddAsync(page, cancellationToken);

    public async Task AddFindingAsync(Finding finding, CancellationToken cancellationToken = default) =>
        await _db.Findings.AddAsync(finding, cancellationToken);

    public async Task AddEvidenceAsync(Evidence evidence, CancellationToken cancellationToken = default) =>
        await _db.Evidences.AddAsync(evidence, cancellationToken);

    public async Task AddCookieObservationAsync(CookieObservation cookie, CancellationToken cancellationToken = default) =>
        await _db.CookieObservations.AddAsync(cookie, cancellationToken);

    public async Task AddThirdPartyObservationAsync(ThirdPartyObservation observation, CancellationToken cancellationToken = default) =>
        await _db.ThirdPartyObservations.AddAsync(observation, cancellationToken);

    public Task RemoveAsync(Analysis analysis, CancellationToken cancellationToken = default)
    {
        _db.Analyses.Remove(analysis);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => _db.SaveChangesAsync(cancellationToken);
}

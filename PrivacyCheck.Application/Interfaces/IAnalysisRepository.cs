using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Application.Interfaces;

public interface IAnalysisRepository
{
    Task<Analysis?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Analysis?> GetByAccessCodeHashAsync(string accessCodeHash, CancellationToken cancellationToken = default);
    Task<AnalysisAttempt?> GetAttemptByIdAsync(Guid attemptId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnalysisAttempt>> GetAttemptsByAnalysisIdAsync(Guid analysisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnalysisStep>> GetStepsByAttemptIdsAsync(IEnumerable<Guid> attemptIds, CancellationToken cancellationToken = default);
    Task<AnalysisAttempt?> GetOldestPendingAttemptAsync(CancellationToken cancellationToken = default);
    Task<bool> HasCancellationRequestedAsync(Guid analysisId, CancellationToken cancellationToken = default);
    Task<AnalysisAttempt?> GetCurrentAttemptAsync(Guid analysisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnalyzedPage>> GetPagesByAttemptIdAsync(Guid attemptId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Finding>> GetFindingsByAttemptIdAsync(Guid attemptId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Evidence>> GetEvidencesByFindingIdsAsync(IEnumerable<Guid> findingIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CookieObservation>> GetCookiesByPageIdsAsync(IEnumerable<Guid> pageIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ThirdPartyObservation>> GetThirdPartiesByPageIdsAsync(IEnumerable<Guid> pageIds, CancellationToken cancellationToken = default);
    Task AddAsync(Analysis analysis, CancellationToken cancellationToken = default);
    Task AddAttemptAsync(AnalysisAttempt attempt, CancellationToken cancellationToken = default);
    Task AddStepsAsync(IEnumerable<AnalysisStep> steps, CancellationToken cancellationToken = default);
    Task AddAnalyzedPageAsync(AnalyzedPage page, CancellationToken cancellationToken = default);
    Task AddFindingAsync(Finding finding, CancellationToken cancellationToken = default);
    Task AddEvidenceAsync(Evidence evidence, CancellationToken cancellationToken = default);
    Task AddCookieObservationAsync(CookieObservation cookie, CancellationToken cancellationToken = default);
    Task AddThirdPartyObservationAsync(ThirdPartyObservation observation, CancellationToken cancellationToken = default);
    Task RemoveAsync(Analysis analysis, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

using PrivacyCheck.Application.DTOs;

namespace PrivacyCheck.Application.Interfaces;

public interface IAnalysisService
{
    Task<CreateAnalysisResponse> CreateAsync(CreateAnalysisRequest request, CancellationToken cancellationToken = default);
    Task<AnalysisResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AnalysisResponse?> GetByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default);
    Task<bool> RequestCancellationAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> RequestCancellationByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default);
    Task<CreateAnalysisResponse?> RetryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default);
}

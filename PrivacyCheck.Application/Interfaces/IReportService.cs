using PrivacyCheck.Application.DTOs;

namespace PrivacyCheck.Application.Interfaces;

public interface IReportService
{
    Task<AnalysisReportResponse?> GetReportByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default);
    Task<AnalysisReportResponse?> GetReportByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

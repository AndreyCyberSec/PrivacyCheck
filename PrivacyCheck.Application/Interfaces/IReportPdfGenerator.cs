namespace PrivacyCheck.Application.Interfaces;

public interface IReportPdfGenerator
{
    byte[] Generate(PrivacyCheck.Application.DTOs.AnalysisReportResponse report);
}

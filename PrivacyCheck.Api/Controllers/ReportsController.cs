using Microsoft.AspNetCore.Mvc;
using PrivacyCheck.Application.Interfaces;

namespace PrivacyCheck.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;
    private readonly IReportPdfGenerator _pdf;

    public ReportsController(IReportService reports, IReportPdfGenerator pdf)
    {
        _reports = reports;
        _pdf = pdf;
    }

    [HttpGet("by-code/{accessCode}")]
    public async Task<ActionResult<PrivacyCheck.Application.DTOs.AnalysisReportResponse>> GetByCode(string accessCode, CancellationToken cancellationToken)
    {
        var report = await _reports.GetReportByAccessCodeAsync(accessCode, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpGet("by-id/{id:guid}")]
    public async Task<ActionResult<PrivacyCheck.Application.DTOs.AnalysisReportResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var report = await _reports.GetReportByIdAsync(id, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpGet("by-code/{accessCode}/pdf")]
    public async Task<IActionResult> GetPdfByCode(string accessCode, CancellationToken cancellationToken)
    {
        var report = await _reports.GetReportByAccessCodeAsync(accessCode, cancellationToken);
        if (report is null) return NotFound();
        var bytes = _pdf.Generate(report);
        return File(bytes, "application/pdf", $"privacycheck-{report.NormalizedDomain}.pdf");
    }
}

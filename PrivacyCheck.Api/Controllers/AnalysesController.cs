using Microsoft.AspNetCore.Mvc;
using PrivacyCheck.Application.DTOs;
using PrivacyCheck.Application.Interfaces;

namespace PrivacyCheck.Api.Controllers;

[ApiController]
[Route("api/analyses")]
public class AnalysesController : ControllerBase
{
    private readonly IAnalysisService _service;

    public AnalysesController(IAnalysisService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<CreateAnalysisResponse>> Create([FromBody] CreateAnalysisRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.AnalysisId }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AnalysisResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("by-code/{accessCode}")]
    public async Task<ActionResult<AnalysisResponse>> GetByCode(string accessCode, CancellationToken cancellationToken)
    {
        var result = await _service.GetByAccessCodeAsync(accessCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var ok = await _service.RequestCancellationAsync(id, cancellationToken);
            return ok ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("by-code/{accessCode}/cancel")]
    public async Task<IActionResult> CancelByCode(string accessCode, CancellationToken cancellationToken)
    {
        try
        {
            var ok = await _service.RequestCancellationByAccessCodeAsync(accessCode, cancellationToken);
            return ok ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("{id:guid}/retry")]
    public async Task<ActionResult<CreateAnalysisResponse>> Retry(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.RetryAsync(id, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpDelete("by-code/{accessCode}")]
    public async Task<IActionResult> DeleteByCode(string accessCode, CancellationToken cancellationToken)
    {
        var ok = await _service.DeleteByAccessCodeAsync(accessCode, cancellationToken);
        return ok ? NoContent() : NotFound();
    }
}

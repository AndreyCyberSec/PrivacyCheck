using System.Security.Cryptography;
using System.Text;
using PrivacyCheck.Application.DTOs;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;

namespace PrivacyCheck.Application.Services;

public class AnalysisService : IAnalysisService
{
    private static readonly (string Name, string Description)[] DefaultSteps =
    [
        ("Validacao", "Valida a URL informada e prepara a analise."),
        ("Coleta", "Coleta paginas publicas e metadados acessiveis."),
        ("Analise", "Analisa indicadores de privacidade e evidencias."),
        ("Consolidacao", "Consolida o resultado e finaliza a tentativa.")
    ];

    private readonly IAnalysisRepository _repository;
    private readonly IUrlSafetyValidator _validator;

    public AnalysisService(IAnalysisRepository repository, IUrlSafetyValidator validator)
    {
        _repository = repository;
        _validator = validator;
    }

    public async Task<CreateAnalysisResponse> CreateAsync(CreateAnalysisRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.TargetUrl))
            throw new ArgumentException("A URL e obrigatoria.", nameof(request));

        var normalizedUrl = NormalizeUrl(request.TargetUrl);
        await _validator.EnsureAllowedAsync(normalizedUrl, cancellationToken);

        var uri = new Uri(normalizedUrl);
        var normalizedDomain = uri.Host.ToLowerInvariant();
        var accessCode = GenerateAccessCode();
        var now = DateTimeOffset.UtcNow;

        var analysis = Analysis.CreateAnalysis(normalizedUrl, normalizedDomain, HashAccessCode(accessCode), now);
        var attempt = AnalysisAttempt.CreatedAnalysisAttempt(analysis.IdAnalysis, analysis.AttemptNumber, now);
        var steps = DefaultSteps
            .Select((s, i) => AnalysisStep.Create(attempt.IdAnalysisAttempt, s.Name, s.Description, i + 1))
            .ToList();

        await _repository.AddAsync(analysis, cancellationToken);
        await _repository.AddAttemptAsync(attempt, cancellationToken);
        await _repository.AddStepsAsync(steps, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return new CreateAnalysisResponse(analysis.IdAnalysis, accessCode, analysis.Status.ToString(), analysis.CreatedAt);
    }

    public async Task<AnalysisResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var analysis = await _repository.GetByIdAsync(id, cancellationToken);
        return analysis is null ? null : await MapAsync(analysis, cancellationToken);
    }

    public async Task<AnalysisResponse?> GetByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessCode)) return null;
        var analysis = await _repository.GetByAccessCodeHashAsync(HashAccessCode(accessCode.Trim()), cancellationToken);
        return analysis is null ? null : await MapAsync(analysis, cancellationToken);
    }

    public async Task<bool> RequestCancellationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var analysis = await _repository.GetByIdAsync(id, cancellationToken);
        if (analysis is null) return false;
        await CancelInternalAsync(analysis, cancellationToken);
        return true;
    }

    public async Task<bool> RequestCancellationByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessCode)) return false;
        var analysis = await _repository.GetByAccessCodeHashAsync(HashAccessCode(accessCode.Trim()), cancellationToken);
        if (analysis is null) return false;
        await CancelInternalAsync(analysis, cancellationToken);
        return true;
    }

    private async Task CancelInternalAsync(Analysis analysis, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        analysis.RequestCancellation(now);

        var attempts = await _repository.GetAttemptsByAnalysisIdAsync(analysis.IdAnalysis, cancellationToken);
        var latestAttempt = attempts.OrderByDescending(a => a.AttemptNumber).FirstOrDefault();
        if (latestAttempt is not null &&
            (latestAttempt.Status == AnalysisStatus.Pending || latestAttempt.Status == AnalysisStatus.Running))
        {
            latestAttempt.MarkAsCancelled(now);
            var steps = await _repository.GetStepsByAttemptIdsAsync([latestAttempt.IdAnalysisAttempt], cancellationToken);
            foreach (var step in steps.Where(s => s.Status == AnalysisStepStatus.Pending || s.Status == AnalysisStepStatus.Running))
            {
                if (step.Status == AnalysisStepStatus.Pending) step.MarkAsSkipped(now);
                else step.MarkAsFailed("Cancelamento solicitado pelo usuario.", now);
            }
        }

        if (analysis.Status is AnalysisStatus.Pending or AnalysisStatus.Running)
            analysis.MarkAsCancelled(now);

        await _repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<CreateAnalysisResponse?> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var analysis = await _repository.GetByIdAsync(id, cancellationToken);
        if (analysis is null) return null;

        var now = DateTimeOffset.UtcNow;
        var attempt = analysis.Retry(now);
        var steps = DefaultSteps
            .Select((s, i) => AnalysisStep.Create(attempt.IdAnalysisAttempt, s.Name, s.Description, i + 1))
            .ToList();

        await _repository.AddAttemptAsync(attempt, cancellationToken);
        await _repository.AddStepsAsync(steps, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return new CreateAnalysisResponse(analysis.IdAnalysis, string.Empty, analysis.Status.ToString(), analysis.CreatedAt);
    }

    public async Task<bool> DeleteByAccessCodeAsync(string accessCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessCode)) return false;
        var analysis = await _repository.GetByAccessCodeHashAsync(HashAccessCode(accessCode.Trim()), cancellationToken);
        if (analysis is null) return false;
        await _repository.RemoveAsync(analysis, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<AnalysisResponse> MapAsync(Analysis analysis, CancellationToken cancellationToken)
    {
        var attempts = await _repository.GetAttemptsByAnalysisIdAsync(analysis.IdAnalysis, cancellationToken);
        var steps = await _repository.GetStepsByAttemptIdsAsync(attempts.Select(a => a.IdAnalysisAttempt), cancellationToken);
        var stepsByAttempt = steps.GroupBy(s => s.AnalysisAttemptId).ToDictionary(g => g.Key, g => (IReadOnlyList<AnalysisStepResponse>)g.OrderBy(x => x.Order).Select(MapStep).ToList());

        var attemptResponses = attempts
            .OrderBy(a => a.AttemptNumber)
            .Select(a => new AnalysisAttemptResponse(
                a.IdAnalysisAttempt, a.AttemptNumber, a.Status.ToString(), a.CreatedAt, a.StartedAt, a.CompletedAt, a.FailureMessage,
                stepsByAttempt.TryGetValue(a.IdAnalysisAttempt, out var s) ? s : Array.Empty<AnalysisStepResponse>()))
            .ToList();

        return new AnalysisResponse(
            analysis.IdAnalysis, analysis.TargetUrl, analysis.NormalizedDomain, analysis.Status.ToString(), analysis.AttemptNumber,
            analysis.CreatedAt, analysis.StartedAt, analysis.CompletedAt, analysis.ExpiresAt, analysis.CancellationRequestedAt, attemptResponses);
    }

    private static AnalysisStepResponse MapStep(AnalysisStep step) =>
        new(step.Name, step.Description, step.Order, step.Status.ToString(), step.StartedAt, step.CompletedAt, step.FailureReason);

    private static string NormalizeUrl(string targetUrl)
    {
        var trimmed = targetUrl.Trim();
        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            trimmed = "https://" + trimmed;
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("A URL informada e invalida.", nameof(targetUrl));
        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        if (string.IsNullOrWhiteSpace(builder.Path)) builder.Path = "/";
        return builder.Uri.ToString();
    }

    private static string GenerateAccessCode()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<char> chars = stackalloc char[10];
        Span<byte> bytes = stackalloc byte[10];
        RandomNumberGenerator.Fill(bytes);
        for (var i = 0; i < chars.Length; i++) chars[i] = alphabet[bytes[i] % alphabet.Length];
        return new string(chars);
    }

    private static string HashAccessCode(string accessCode)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(accessCode.ToUpperInvariant()));
        return Convert.ToHexString(bytes);
    }
}

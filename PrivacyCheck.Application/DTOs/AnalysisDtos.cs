namespace PrivacyCheck.Application.DTOs;

public record CreateAnalysisRequest(string TargetUrl);

public record CreateAnalysisResponse(Guid AnalysisId, string AccessCode, string Status, DateTimeOffset CreatedAt);

public record AnalysisStepResponse(string Name, string Description, int Order, string Status, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, string? FailureReason);

public record AnalysisAttemptResponse(Guid AttemptId, int AttemptNumber, string Status, DateTimeOffset CreatedAt, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, string? FailureMessage, IReadOnlyList<AnalysisStepResponse> Steps);

public record AnalysisResponse(
    Guid AnalysisId,
    string TargetUrl,
    string NormalizedDomain,
    string Status,
    int AttemptNumber,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? CancellationRequestedAt,
    IReadOnlyList<AnalysisAttemptResponse> Attempts);

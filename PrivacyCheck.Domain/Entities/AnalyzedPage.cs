using PrivacyCheck.Domain.Enums;
using System.Security.Cryptography;
using System.Text;

namespace PrivacyCheck.Domain.Entities
{
    public class AnalyzedPage
    {
        public Guid IdAnalyzedPage { get; private set; }

        public Guid AnalysisAttemptId { get; private set; }

        public string Url { get; private set; } = string.Empty;

        public string NormalizedUrl { get; private set; } = string.Empty;

        public string NormalizedUrlHash { get; private set; } = string.Empty;

        public int? HttpStatusCode { get; private set; }

        public string? ContentType { get; private set; }

        public int Depth { get; private set; }

        public AnalyzedPageStatus Status { get; private set; }

        public DateTimeOffset DiscoveredAt { get; private set; }

        public DateTimeOffset? StartedAt { get; private set; }

        public DateTimeOffset? AnalyzedAt { get; private set; }

        public string? FailureReason { get; private set; }

        public AnalysisAttempt AnalysisAttempt { get; private set; } = null!;

        protected AnalyzedPage()
        {
        }

        private AnalyzedPage(
            Guid analysisAttemptId,
            string url,
            string normalizedUrl,
            int depth,
            DateTimeOffset discoveredAt)
        {
            IdAnalyzedPage = Guid.NewGuid();
            AnalysisAttemptId = analysisAttemptId;
            Url = url.Trim();
            NormalizedUrl = normalizedUrl.Trim();
            NormalizedUrlHash = GenerateUrlHash(normalizedUrl);
            Depth = depth;
            DiscoveredAt = discoveredAt;

            Status = AnalyzedPageStatus.Pending;
        }

        public static AnalyzedPage Create(
            Guid analysisAttemptId,
            string url,
            string normalizedUrl,
            int depth,
            DateTimeOffset discoveredAt)
        {
            if (analysisAttemptId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da tentativa � obrigat�rio.",
                    nameof(analysisAttemptId));

            ValidateUrl(url, nameof(url));
            ValidateNormalizedUrl(normalizedUrl);

            if (depth < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(depth),
                    "A profundidade n�o pode ser negativa.");

            return new AnalyzedPage(
                analysisAttemptId,
                url,
                normalizedUrl,
                depth,
                discoveredAt);
        }

        public void Start(DateTimeOffset startedAt)
        {
            if (Status != AnalyzedPageStatus.Pending)
                throw new InvalidOperationException(
                    "Somente p�ginas pendentes podem ser processadas.");

            if (startedAt < DiscoveredAt)
                throw new ArgumentException(
                    "A data de in�cio n�o pode ser anterior � descoberta.",
                    nameof(startedAt));

            StartedAt = startedAt;
            Status = AnalyzedPageStatus.Processing;
        }

        public void Complete(
            int httpStatusCode,
            string? contentType,
            DateTimeOffset analyzedAt)
        {
            if (Status != AnalyzedPageStatus.Processing)
                throw new InvalidOperationException(
                    "Somente p�ginas em processamento podem ser conclu�das.");

            ValidateFinishDate(analyzedAt);
            ValidateHttpStatusCode(httpStatusCode);

            if (contentType?.Length > 200)
                throw new ArgumentException(
                    "O tipo de conte�do n�o pode exceder 200 caracteres.",
                    nameof(contentType));

            HttpStatusCode = httpStatusCode;
            ContentType = contentType?.Trim();
            AnalyzedAt = analyzedAt;
            Status = AnalyzedPageStatus.Completed;
        }

        public void MarkAsFailed(
            string failureReason,
            DateTimeOffset failedAt)
        {
            if (Status != AnalyzedPageStatus.Processing)
                throw new InvalidOperationException(
                    "Somente p�ginas em processamento podem falhar.");

            ValidateFinishDate(failedAt);

            if (string.IsNullOrWhiteSpace(failureReason))
                throw new ArgumentException(
                    "O motivo da falha � obrigat�rio.",
                    nameof(failureReason));

            if (failureReason.Trim().Length > 2000)
                throw new ArgumentException(
                    "O motivo da falha n�o pode exceder 2000 caracteres.",
                    nameof(failureReason));

            FailureReason = failureReason.Trim();
            AnalyzedAt = failedAt;
            Status = AnalyzedPageStatus.Failed;
        }

        public void MarkAsSkipped(DateTimeOffset skippedAt)
        {
            if (Status != AnalyzedPageStatus.Pending)
                throw new InvalidOperationException(
                    "Somente p�ginas pendentes podem ser ignoradas.");

            if (skippedAt < DiscoveredAt)
                throw new ArgumentException(
                    "A data de exclus�o n�o pode ser anterior � descoberta.",
                    nameof(skippedAt));

            AnalyzedAt = skippedAt;
            Status = AnalyzedPageStatus.Skipped;
        }

        private void ValidateFinishDate(DateTimeOffset finishDate)
        {
            var minimumDate = StartedAt ?? DiscoveredAt;

            if (finishDate < minimumDate)
                throw new ArgumentException(
                    "A data de finaliza��o n�o pode ser anterior � descoberta ou ao in�cio.",
                    nameof(finishDate));
        }

        private static void ValidateUrl(string url, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException(
                    "A URL � obrigat�ria.",
                    parameterName);

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "A URL informada � inv�lida.",
                    parameterName);
            }
        }

        private static void ValidateNormalizedUrl(string normalizedUrl)
        {
            if (string.IsNullOrWhiteSpace(normalizedUrl))
                throw new ArgumentException(
                    "A URL normalizada � obrigat�ria.",
                    nameof(normalizedUrl));

            if (!Uri.TryCreate(
                normalizedUrl,
                UriKind.Absolute,
                out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "A URL normalizada � inv�lida.",
                    nameof(normalizedUrl));
            }
        }

        private static void ValidateHttpStatusCode(int statusCode)
        {
            if (statusCode < 100 || statusCode > 599)
                throw new ArgumentOutOfRangeException(
                    nameof(statusCode),
                    "O c�digo HTTP deve estar entre 100 e 599.");
        }

        private static string GenerateUrlHash(string normalizedUrl)
        {
            byte[] hashBytes = SHA256.HashData(
                Encoding.UTF8.GetBytes(normalizedUrl));

            return Convert.ToHexString(hashBytes);
        }
    }
}

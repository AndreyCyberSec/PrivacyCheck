using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class Analysis
    {
        public Guid IdAnalysis { get; private set; }
        public string TargetUrl { get; private set; } = string.Empty;
        public string NormalizedDomain { get; private set; } = string.Empty;
        public string AccessCodeHash { get; private set; } = string.Empty;
        public AnalysisStatus Status { get; private set; }
        public int AttemptNumber { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset? StartedAt { get; private set; }
        public DateTimeOffset? CompletedAt { get; private set; }
        public DateTimeOffset? ExpiresAt { get; private set; }
        public DateTimeOffset? CancellationRequestedAt { get; private set; }

        protected Analysis()
        {
        }

        public Analysis(
        string targetUrl,
        string normalizedDomain,
        string accessCodeHash,
        DateTimeOffset createdAt)
        {
            if (string.IsNullOrWhiteSpace(targetUrl))
                throw new ArgumentException(
                    "A URL é obrigatória.", nameof(targetUrl));

            if (!Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "A URL informada é inválida.", nameof(targetUrl));
            }

            if (string.IsNullOrWhiteSpace(normalizedDomain))
                throw new ArgumentException(
                    "O domínio normalizado é obrigatório.", nameof(normalizedDomain));

            if (string.IsNullOrWhiteSpace(accessCodeHash))
                throw new ArgumentException(
                    "O hash do código de consulta é obrigatório.", nameof(accessCodeHash));

            IdAnalysis = Guid.NewGuid();
            TargetUrl = targetUrl;
            NormalizedDomain = normalizedDomain;
            AccessCodeHash = accessCodeHash;

            Status = AnalysisStatus.Peding;
            AttemptNumber = 1;
            CreatedAt = createdAt;
        }

    }
}

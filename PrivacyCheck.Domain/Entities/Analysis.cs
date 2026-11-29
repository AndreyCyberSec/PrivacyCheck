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

        private Analysis(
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

            Status = AnalysisStatus.Pending;
            AttemptNumber = 1;
            CreatedAt = createdAt;
        }

        public static Analysis CreateAnalysis(string targetUrl, string normalizeDomain, string accessCodeHash, DateTimeOffset createdAt)
        {
            return new Analysis(targetUrl, normalizeDomain, accessCodeHash, createdAt);
        }

        public void Start(DateTimeOffset startedAt)
        {
            if (Status != AnalysisStatus.Pending)
                throw new InvalidOperationException(
                    "Somente análises pendentes podem ser iniciadas.");

            if (CancellationRequestedAt.HasValue)
                throw new InvalidOperationException(
                    "Não é possível iniciar uma análise com cancelamento solicitado.");

            if (startedAt < CreatedAt)
                throw new ArgumentException(
                    "A data de início não pode ser anterior à criação.");

            Status = AnalysisStatus.Running;
            StartedAt = startedAt;
        }

        public void Complete(DateTimeOffset completedAt)
        {
            if (Status != AnalysisStatus.Running)
                throw new InvalidOperationException(
                    "Somente análises em execução podem ser concluídas.");

            if (CancellationRequestedAt.HasValue)
                throw new InvalidOperationException(
                    "Não é possível concluir uma análise com cancelamento solicitado.");

            Finish(completedAt, AnalysisStatus.Completed);
        }

        public void RequestCancellation(DateTimeOffset requestedAt)
        {
            if (Status != AnalysisStatus.Pending &&
                Status != AnalysisStatus.Running)
            {
                throw new InvalidOperationException(
                    "Esta análise não pode mais ser cancelada.");
            }

            if (requestedAt < CreatedAt ||
                (StartedAt.HasValue && requestedAt < StartedAt.Value))
            {
                throw new ArgumentException(
                    "A data da solicitação de cancelamento é inválida.");
            }

            if (!CancellationRequestedAt.HasValue)
                CancellationRequestedAt = requestedAt;
        }

        public void MarkAsCancelled(DateTimeOffset cancelledAt)
        {
            if (Status != AnalysisStatus.Pending &&
                Status != AnalysisStatus.Running)
            {
                throw new InvalidOperationException(
                    "Esta análise não pode ser cancelada.");
            }

            if (!CancellationRequestedAt.HasValue)
                throw new InvalidOperationException(
                    "O cancelamento precisa ser solicitado primeiro.");

            Finish(cancelledAt, AnalysisStatus.Cancelled);
        }

        public void MarkAsFailed(DateTimeOffset failedAt)
        {
            if (Status != AnalysisStatus.Running)
                throw new InvalidOperationException(
                    "Somente análises em execução podem falhar.");

            if (CancellationRequestedAt.HasValue)
                throw new InvalidOperationException(
                    "Uma análise com cancelamento solicitado deve ser tratada como cancelada.");

            Finish(failedAt, AnalysisStatus.Failed);
        }

        public AnalysisAttempt Retry(DateTimeOffset retryAt)
        {
            if (Status != AnalysisStatus.Failed)
                throw new InvalidOperationException(
                    "Somente análises com falha podem ser reiniciadas.");

            if (AttemptNumber >= 3)
                throw new InvalidOperationException(
                    "O limite máximo de 3 tentativas foi atingido.");

            if (!CompletedAt.HasValue || !ExpiresAt.HasValue)
                throw new InvalidOperationException(
                    "A análise não possui datas de finalização válidas.");

            if (retryAt < CompletedAt.Value)
                throw new ArgumentException(
                    "A nova tentativa não pode ocorrer antes da falha anterior.");

            if (retryAt >= ExpiresAt.Value)
                throw new InvalidOperationException(
                    "O prazo de retenção desta análise expirou.");

            var newAttempt = AnalysisAttempt.CreatedAnalysisAttempt(
               IdAnalysis,
               AttemptNumber + 1,
               retryAt);

            AttemptNumber++;
            Status = AnalysisStatus.Pending;
            

            StartedAt = null;
            CompletedAt = null;
            ExpiresAt = null;
            CancellationRequestedAt = null;

            return newAttempt;
        }

        private void Finish(
       DateTimeOffset finishedAt,
       AnalysisStatus finalStatus)
        {
            if (finishedAt < CreatedAt ||
                (StartedAt.HasValue && finishedAt < StartedAt.Value))
            {
                throw new ArgumentException(
                    "A data de finalização não pode ser anterior à criação ou ao início.");
            }

            CompletedAt = finishedAt;
            ExpiresAt = finishedAt.AddDays(30);
            Status = finalStatus;
        }

    }
}

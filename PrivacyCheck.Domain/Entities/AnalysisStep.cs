using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class AnalysisStep
    {
        public Guid IdAnalysisStep { get; private set; }

        public Guid AnalysisAttemptId { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public string Description { get; private set; } = string.Empty;

        public int Order { get; private set; }

        public AnalysisStepStatus Status { get; private set; }

        public DateTimeOffset? StartedAt { get; private set; }

        public DateTimeOffset? CompletedAt { get; private set; }

        public string? FailureReason { get; private set; }

        public AnalysisAttempt AnalysisAttempt { get; private set; } = null!;

        protected AnalysisStep()
        {
        }

        private AnalysisStep(
            Guid analysisAttemptId,
            string name,
            string description,
            int order)
        {
            IdAnalysisStep = Guid.NewGuid();
            AnalysisAttemptId = analysisAttemptId;
            Name = name.Trim();
            Description = description.Trim();
            Order = order;

            Status = AnalysisStepStatus.Pending;
        }

        public static AnalysisStep Create(
            Guid analysisAttemptId,
            string name,
            string description,
            int order)
        {
            if (analysisAttemptId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da tentativa é obrigatório.",
                    nameof(analysisAttemptId));

            ValidateName(name);
            ValidateDescription(description);

            if (order <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(order),
                    "A ordem da etapa deve ser maior que zero.");

            return new AnalysisStep(
                analysisAttemptId,
                name,
                description,
                order);
        }

        public void Start(DateTimeOffset startedAt)
        {
            if (Status != AnalysisStepStatus.Pending)
                throw new InvalidOperationException(
                    "Somente etapas pendentes podem ser iniciadas.");

            StartedAt = startedAt;
            Status = AnalysisStepStatus.Running;
        }

        public void Complete(DateTimeOffset completedAt)
        {
            if (Status != AnalysisStepStatus.Running)
                throw new InvalidOperationException(
                    "Somente etapas em execução podem ser concluídas.");

            ValidateFinishDate(completedAt);

            CompletedAt = completedAt;
            Status = AnalysisStepStatus.Completed;
        }

        public void MarkAsFailed(
            string failureReason,
            DateTimeOffset failedAt)
        {
            if (Status != AnalysisStepStatus.Running)
                throw new InvalidOperationException(
                    "Somente etapas em execução podem falhar.");

            ValidateFinishDate(failedAt);
            ValidateFailureReason(failureReason);

            FailureReason = failureReason.Trim();
            CompletedAt = failedAt;
            Status = AnalysisStepStatus.Failed;
        }

        public void MarkAsSkipped(DateTimeOffset skippedAt)
        {
            if (Status != AnalysisStepStatus.Pending)
                throw new InvalidOperationException(
                    "Somente etapas pendentes podem ser ignoradas.");

            CompletedAt = skippedAt;
            Status = AnalysisStepStatus.Skipped;
        }

        private void ValidateFinishDate(DateTimeOffset finishDate)
        {
            if (!StartedAt.HasValue)
                throw new InvalidOperationException(
                    "A etapa não possui uma data de início.");

            if (finishDate < StartedAt.Value)
                throw new ArgumentException(
                    "A data de finalização não pode ser anterior ao início.",
                    nameof(finishDate));
        }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "O nome da etapa é obrigatório.",
                    nameof(name));

            if (name.Trim().Length > 100)
                throw new ArgumentException(
                    $"O nome da etapa não pode exceder 100 caracteres.",
                    nameof(name));
        }

        private static void ValidateDescription(string description)
        {
            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException(
                    "A descrição da etapa é obrigatória.",
                    nameof(description));

            if (description.Trim().Length > 500)
                throw new ArgumentException(
                    $"A descrição não pode exceder 500  caracteres.",
                    nameof(description));
        }

        private static void ValidateFailureReason(string failureReason)
        {
            if (string.IsNullOrWhiteSpace(failureReason))
                throw new ArgumentException(
                    "O motivo da falha é obrigatório.",
                    nameof(failureReason));

            if (failureReason.Trim().Length > 2000)
                throw new ArgumentException(
                    $"O motivo da falha não pode exceder 2000 caracteres.",
                    nameof(failureReason));
        }
    }
}

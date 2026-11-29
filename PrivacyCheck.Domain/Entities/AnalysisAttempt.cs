using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class AnalysisAttempt
    {
        public Guid IdAnalysisAttempt { get; private set; }

        public Guid AnalysisId { get; private set; }

        public int AttemptNumber { get; private set; }

        public AnalysisStatus Status { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }

        public DateTimeOffset? StartedAt { get; private set; }

        public DateTimeOffset? CompletedAt { get; private set; }

        public string? FailureReason { get; private set; }

        public string? FailureMessage { get; private set; }

        public Analysis Analysis { get; private set; } = null!;

        protected AnalysisAttempt()
        {
        }

        private AnalysisAttempt(Guid analysisId,
        int attemptNumber,
        DateTimeOffset createdAt)
        {
            IdAnalysisAttempt = Guid.NewGuid();
            AnalysisId = analysisId;
            AttemptNumber = attemptNumber;
            Status = AnalysisStatus.Pending;
            CreatedAt = createdAt;
        }

        public static AnalysisAttempt CreatedAnalysisAttempt(Guid analysisId,
        int attemptNumber,
        DateTimeOffset createdAt)
        {
            if (analysisId == Guid.Empty)
                throw new ArgumentException(
                    "The analysis ID cannot be empty.",
                    nameof(analysisId));

            if (attemptNumber <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(attemptNumber),
                    "The attempt number must be greater than zero.");

            return new AnalysisAttempt(analysisId, attemptNumber, createdAt);

        }

        public void Start(DateTimeOffset startedAt)
        {
            if (Status != AnalysisStatus.Pending)
                throw new InvalidOperationException(
                    "Only pending attempts can be started.");

            if (startedAt < CreatedAt)
                throw new ArgumentException(
                    "The start date cannot be earlier than the creation date.",
                    nameof(startedAt));

            StartedAt = startedAt;
            Status = AnalysisStatus.Running;
        }


        public void Complete(DateTimeOffset completedAt)
        {
            if (Status != AnalysisStatus.Running)
                throw new InvalidOperationException(
                    "Only running attempts can be completed.");

            ValidateFinishDate(completedAt);

            CompletedAt = completedAt;
            Status = AnalysisStatus.Completed;
        }


        public void MarkAsFailed(
               string failureReason,
               string failureMessage,
               DateTimeOffset failedAt)
        {
            if (Status != AnalysisStatus.Running)
                throw new InvalidOperationException(
                    "Only running attempts can be marked as failed.");

            ValidateFinishDate(failedAt);

            ValidateFailureReason(failureReason);
            ValidateFailureMessage(failureMessage);

            FailureReason = failureReason.Trim();
            FailureMessage = failureMessage.Trim();

            CompletedAt = failedAt;
            Status = AnalysisStatus.Failed;
        }

        public void MarkAsCancelled(DateTimeOffset cancelledAt)
        {
            if (Status != AnalysisStatus.Pending &&
                Status != AnalysisStatus.Running)
            {
                throw new InvalidOperationException(
                    "Only pending or running attempts can be cancelled.");
            }

            ValidateFinishDate(cancelledAt);

            CompletedAt = cancelledAt;
            Status = AnalysisStatus.Cancelled;
        }

        private void ValidateFinishDate(DateTimeOffset finishDate)
        {
            var minimumDate = StartedAt ?? CreatedAt;

            if (finishDate < minimumDate)
                throw new ArgumentException(
                    "The finish date cannot be earlier than the creation or start date.",
                    nameof(finishDate));
        }

        private static void ValidateFailureReason(string failureReason)
        {
            if (string.IsNullOrWhiteSpace(failureReason))
                throw new ArgumentException(
                    "The technical failure reason cannot be empty.",
                    nameof(failureReason));

            if (failureReason.Trim().Length > 2000)
                throw new ArgumentException(
                    $"The technical failure reason cannot exceed {2000} characters.",
                    nameof(failureReason));
        }

        private static void ValidateFailureMessage(string failureMessage)
        {
            if (string.IsNullOrWhiteSpace(failureMessage))
                throw new ArgumentException(
                    "The user-facing failure message cannot be empty.",
                    nameof(failureMessage));

            if (failureMessage.Trim().Length > 500)
                throw new ArgumentException(
                    $"The user-facing failure message cannot exceed {500} characters.",
                    nameof(failureMessage));
        }


    }
}

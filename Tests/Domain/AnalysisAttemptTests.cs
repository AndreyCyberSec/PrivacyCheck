using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Tests.Domain
{
    public class AnalysisAttemptTests
    {
        private static readonly DateTimeOffset BaseDate =
        new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

        private static AnalysisAttempt CreateAttempt()
        {
            return AnalysisAttempt.CreatedAnalysisAttempt(
                Guid.NewGuid(),
                1,
                BaseDate);
        }

        [Fact]
        public void Constructor_ShouldCreatePendingAttempt()
        {
            var analysisId = Guid.NewGuid();

            var attempt = AnalysisAttempt.CreatedAnalysisAttempt(
                analysisId,
                1,
                BaseDate);

            Assert.NotEqual(Guid.Empty, attempt.IdAnalysisAttempt);
            Assert.Equal(analysisId, attempt.AnalysisId);
            Assert.Equal(1, attempt.AttemptNumber);
            Assert.Equal(AnalysisStatus.Pending, attempt.Status);
            Assert.Equal(BaseDate, attempt.CreatedAt);
            Assert.Null(attempt.StartedAt);
            Assert.Null(attempt.CompletedAt);
        }

        [Fact]
        public void Constructor_ShouldRejectEmptyAnalysisId()
        {
            Assert.Throws<ArgumentException>(() =>
                 AnalysisAttempt.CreatedAnalysisAttempt(
                    Guid.Empty,
                    1,
                    BaseDate));
        }

        [Fact]
        public void Constructor_ShouldRejectInvalidAttemptNumber()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                 AnalysisAttempt.CreatedAnalysisAttempt(
                    Guid.NewGuid(),
                    0,
                    BaseDate));
        }

        [Fact]
        public void Start_ShouldChangeStatusToRunning()
        {
            var attempt = CreateAttempt();
            var startDate = BaseDate.AddMinutes(5);

            attempt.Start(startDate);

            Assert.Equal(AnalysisStatus.Running, attempt.Status);
            Assert.Equal(startDate, attempt.StartedAt);
        }

        [Fact]
        public void Start_ShouldRejectAttemptThatIsNotPending()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            Assert.Throws<InvalidOperationException>(() =>
                attempt.Start(BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void Start_ShouldRejectDateBeforeCreation()
        {
            var attempt = CreateAttempt();

            Assert.Throws<ArgumentException>(() =>
                attempt.Start(BaseDate.AddMinutes(-1)));
        }

        [Fact]
        public void Complete_ShouldChangeStatusToCompleted()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            var completedAt = BaseDate.AddMinutes(20);

            attempt.Complete(completedAt);

            Assert.Equal(AnalysisStatus.Completed, attempt.Status);
            Assert.Equal(completedAt, attempt.CompletedAt);
        }

        [Fact]
        public void Complete_ShouldRejectAttemptThatIsNotRunning()
        {
            var attempt = CreateAttempt();

            Assert.Throws<InvalidOperationException>(() =>
                attempt.Complete(BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void Complete_ShouldRejectDateBeforeStart()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(10));

            Assert.Throws<ArgumentException>(() =>
                attempt.Complete(BaseDate.AddMinutes(5)));
        }

        [Fact]
        public void MarkAsFailed_ShouldStoreTechnicalAndUserMessages()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            const string technicalReason =
                "ConnectionTimeoutException: Connection timed out.";

            const string userMessage =
                "Não foi possível acessar o site. Tente novamente.";

            var failedAt = BaseDate.AddMinutes(15);

            attempt.MarkAsFailed(
                technicalReason,
                userMessage,
                failedAt);

            Assert.Equal(AnalysisStatus.Failed, attempt.Status);
            Assert.Equal(technicalReason, attempt.FailureReason);
            Assert.Equal(userMessage, attempt.FailureMessage);
            Assert.Equal(failedAt, attempt.CompletedAt);
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectAttemptThatIsNotRunning()
        {
            var attempt = CreateAttempt();

            Assert.Throws<InvalidOperationException>(() =>
                attempt.MarkAsFailed(
                    "Technical error",
                    "An error occurred.",
                    BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectEmptyTechnicalReason()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            Assert.Throws<ArgumentException>(() =>
                attempt.MarkAsFailed(
                    " ",
                    "An error occurred.",
                    BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectEmptyUserMessage()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            Assert.Throws<ArgumentException>(() =>
                attempt.MarkAsFailed(
                    "Technical error",
                    " ",
                    BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectTechnicalReasonAboveLimit()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            var reason = new string(
                'A',
                2000 + 1);

            Assert.Throws<ArgumentException>(() =>
                attempt.MarkAsFailed(
                    reason,
                    "An error occurred.",
                    BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectUserMessageAboveLimit()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            var message = new string(
                'A',
                500 + 1);

            Assert.Throws<ArgumentException>(() =>
                attempt.MarkAsFailed(
                    "Technical error",
                    message,
                    BaseDate.AddMinutes(10)));
        }

        [Fact]
        public void MarkAsCancelled_ShouldCancelPendingAttempt()
        {
            var attempt = CreateAttempt();

            var cancelledAt = BaseDate.AddMinutes(5);

            attempt.MarkAsCancelled(cancelledAt);

            Assert.Equal(AnalysisStatus.Cancelled, attempt.Status);
            Assert.Equal(cancelledAt, attempt.CompletedAt);
        }

        [Fact]
        public void MarkAsCancelled_ShouldCancelRunningAttempt()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            var cancelledAt = BaseDate.AddMinutes(10);

            attempt.MarkAsCancelled(cancelledAt);

            Assert.Equal(AnalysisStatus.Cancelled, attempt.Status);
            Assert.Equal(cancelledAt, attempt.CompletedAt);
        }

        [Fact]
        public void MarkAsCancelled_ShouldRejectCompletedAttempt()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));
            attempt.Complete(BaseDate.AddMinutes(10));

            Assert.Throws<InvalidOperationException>(() =>
                attempt.MarkAsCancelled(BaseDate.AddMinutes(15)));
        }

        [Fact]
        public void MarkAsCancelled_ShouldRejectFailedAttempt()
        {
            var attempt = CreateAttempt();

            attempt.Start(BaseDate.AddMinutes(5));

            attempt.MarkAsFailed(
                "Technical error",
                "An error occurred.",
                BaseDate.AddMinutes(10));

            Assert.Throws<InvalidOperationException>(() =>
                attempt.MarkAsCancelled(BaseDate.AddMinutes(15)));
        }

    }
}

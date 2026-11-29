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
    public class AnalysisTests
    {
        private static readonly DateTimeOffset CreatedAt =
       new(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

        private static Analysis CreateAnalysis()
        {
            return Analysis.CreateAnalysis(
                "https://exemplo.com/produtos",
                "exemplo.com",
                "hash-do-codigo-de-consulta",
                CreatedAt
            );
        }
        [Fact]
        public void Constructor_ShouldCreateAnalysis_WhenDataIsValid()
        {
            // Arrange
            var analysis = CreateAnalysis();

            // Assert
            Assert.NotEqual(Guid.Empty, analysis.IdAnalysis);
            Assert.Equal("https://exemplo.com/produtos", analysis.TargetUrl);
            Assert.Equal("exemplo.com", analysis.NormalizedDomain);
            Assert.Equal("hash-do-codigo-de-consulta", analysis.AccessCodeHash);
            Assert.Equal(AnalysisStatus.Pending, analysis.Status);
            Assert.Equal(1, analysis.AttemptNumber);
            Assert.Equal(CreatedAt, analysis.CreatedAt);
        }
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_ShouldThrow_WhenTargetUrlIsEmpty(string url)
        {
            Assert.Throws<ArgumentException>(() =>
                Analysis.CreateAnalysis(
                    url,
                    "exemplo.com",
                    "hash",
                    CreatedAt
                ));
        }

        [Theory]
        [InlineData("exemplo.com")]
        [InlineData("ftp://exemplo.com")]
        [InlineData("javascript:alert(1)")]
        public void Constructor_ShouldThrow_WhenTargetUrlIsInvalid(string url)
        {
            Assert.Throws<ArgumentException>(() =>
                 Analysis.CreateAnalysis(
                    url,
                    "exemplo.com",
                    "hash",
                    CreatedAt
                ));
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenDomainIsEmpty()
        {
            Assert.Throws<ArgumentException>(() =>
                 Analysis.CreateAnalysis(
                    "https://exemplo.com",
                    "",
                    "hash",
                    CreatedAt
                ));
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenAccessCodeHashIsEmpty()
        {
            Assert.Throws<ArgumentException>(() =>
                 Analysis.CreateAnalysis(
                    "https://exemplo.com",
                    "exemplo.com",
                    "",
                    CreatedAt
                ));
        }

        // 2. TESTES DE INÍCIO

        [Fact]
        public void Start_ShouldChangeStatusToRunning()
        {
            // Arrange
            var analysis = CreateAnalysis();
            var startedAt = CreatedAt.AddMinutes(5);

            // Act
            analysis.Start(startedAt);

            // Assert
            Assert.Equal(AnalysisStatus.Running, analysis.Status);
            Assert.Equal(startedAt, analysis.StartedAt);
        }

        [Fact]
        public void Start_ShouldThrow_WhenAnalysisIsNotPending()
        {
            var analysis = CreateAnalysis();

            analysis.Start(CreatedAt.AddMinutes(5));

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Start(CreatedAt.AddMinutes(10)));
        }

        [Fact]
        public void Start_ShouldThrow_WhenCancellationWasRequested()
        {
            var analysis = CreateAnalysis();

            analysis.RequestCancellation(CreatedAt.AddMinutes(1));

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Start(CreatedAt.AddMinutes(2)));
        }

        [Fact]
        public void Start_ShouldThrow_WhenDateIsBeforeCreation()
        {
            var analysis = CreateAnalysis();

            Assert.Throws<ArgumentException>(() =>
                analysis.Start(CreatedAt.AddMinutes(-1)));
        }

        // 3. TESTES DE CONCLUSÃO

        [Fact]
        public void Complete_ShouldFinishAnalysisAndSetExpiration()
        {
            // Arrange
            var analysis = CreateAnalysis();
            var startedAt = CreatedAt.AddMinutes(5);
            var completedAt = startedAt.AddMinutes(30);

            analysis.Start(startedAt);

            // Act
            analysis.Complete(completedAt);

            // Assert
            Assert.Equal(AnalysisStatus.Completed, analysis.Status);
            Assert.Equal(completedAt, analysis.CompletedAt);
            Assert.Equal(completedAt.AddDays(30), analysis.ExpiresAt);
        }

        [Fact]
        public void Complete_ShouldThrow_WhenAnalysisIsNotRunning()
        {
            var analysis = CreateAnalysis();

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Complete(CreatedAt.AddMinutes(5)));
        }

        // 4. TESTES DE CANCELAMENTO

        [Fact]
        public void RequestCancellation_ShouldRegisterRequest()
        {
            var analysis = CreateAnalysis();
            var requestedAt = CreatedAt.AddMinutes(5);

            analysis.Start(CreatedAt.AddMinutes(2));

            analysis.RequestCancellation(requestedAt);

            Assert.Equal(requestedAt, analysis.CancellationRequestedAt);
            Assert.Equal(AnalysisStatus.Running, analysis.Status);
        }

        [Fact]
        public void MarkAsCancelled_ShouldFinishAnalysis()
        {
            // Arrange
            var analysis = CreateAnalysis();
            var startedAt = CreatedAt.AddMinutes(2);
            var requestedAt = CreatedAt.AddMinutes(5);
            var cancelledAt = CreatedAt.AddMinutes(6);

            analysis.Start(startedAt);
            analysis.RequestCancellation(requestedAt);

            // Act
            analysis.MarkAsCancelled(cancelledAt);

            // Assert
            Assert.Equal(AnalysisStatus.Cancelled, analysis.Status);
            Assert.Equal(cancelledAt, analysis.CompletedAt);
            Assert.Equal(cancelledAt.AddDays(30), analysis.ExpiresAt);
        }

        [Fact]
        public void MarkAsCancelled_ShouldThrow_WhenCancellationWasNotRequested()
        {
            var analysis = CreateAnalysis();

            analysis.Start(CreatedAt.AddMinutes(2));

            Assert.Throws<InvalidOperationException>(() =>
                analysis.MarkAsCancelled(CreatedAt.AddMinutes(5)));
        }

        // 5. TESTES DE FALHA

        [Fact]
        public void MarkAsFailed_ShouldRegisterFailureAndExpiration()
        {
            // Arrange
            var analysis = CreateAnalysis();
            var startedAt = CreatedAt.AddMinutes(5);
            var failedAt = startedAt.AddMinutes(10);

            analysis.Start(startedAt);

            // Act
            analysis.MarkAsFailed(failedAt);

            // Assert
            Assert.Equal(AnalysisStatus.Failed, analysis.Status);
            Assert.Equal(failedAt, analysis.CompletedAt);
            Assert.Equal(failedAt.AddDays(30), analysis.ExpiresAt);
        }

        [Fact]
        public void MarkAsFailed_ShouldThrow_WhenAnalysisIsNotRunning()
        {
            var analysis = CreateAnalysis();

            Assert.Throws<InvalidOperationException>(() =>
                analysis.MarkAsFailed(CreatedAt.AddMinutes(5)));
        }

        // 6. TESTES DE NOVA TENTATIVA

        [Fact]
        public void Retry_ShouldResetExecutionAndIncrementAttemptNumber()
        {
            // Arrange
            var analysis = CreateAnalysis();

            var startedAt = CreatedAt.AddMinutes(5);
            var failedAt = startedAt.AddMinutes(10);
            var retryAt = failedAt.AddMinutes(5);

            analysis.Start(startedAt);
            analysis.MarkAsFailed(failedAt);

            // Act
            analysis.Retry(retryAt);

            // Assert
            Assert.Equal(AnalysisStatus.Pending, analysis.Status);
            Assert.Equal(2, analysis.AttemptNumber);

            Assert.Null(analysis.StartedAt);
            Assert.Null(analysis.CompletedAt);
            Assert.Null(analysis.ExpiresAt);
            Assert.Null(analysis.CancellationRequestedAt);
        }

        [Fact]
        public void Retry_ShouldPreserveAnalysisIdentityAndAccessCode()
        {
            var analysis = CreateAnalysis();

            var originalId = analysis.IdAnalysis;
            var originalHash = analysis.AccessCodeHash;

            analysis.Start(CreatedAt.AddMinutes(5));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(10));
            analysis.Retry(CreatedAt.AddMinutes(15));

            Assert.Equal(originalId, analysis.IdAnalysis);
            Assert.Equal(originalHash, analysis.AccessCodeHash);
        }

        [Fact]
        public void Retry_ShouldThrow_WhenMaximumAttemptsAreReached()
        {
            // Arrange
            var analysis = CreateAnalysis();

            // Primeira tentativa
            analysis.Start(CreatedAt.AddMinutes(1));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(2));

            // Segunda tentativa
            analysis.Retry(CreatedAt.AddMinutes(3));
            analysis.Start(CreatedAt.AddMinutes(4));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(5));

            // Terceira tentativa
            analysis.Retry(CreatedAt.AddMinutes(6));
            analysis.Start(CreatedAt.AddMinutes(7));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(8));

            // Act e Assert
            Assert.Equal(3, analysis.AttemptNumber);

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Retry(CreatedAt.AddMinutes(9)));
        }

        [Fact]
        public void Retry_ShouldThrow_WhenRetentionPeriodHasExpired()
        {
            var analysis = CreateAnalysis();

            analysis.Start(CreatedAt.AddMinutes(1));

            var failedAt = CreatedAt.AddMinutes(2);

            analysis.MarkAsFailed(failedAt);

            var expirationDate = failedAt.AddDays(30);

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Retry(expirationDate));
        }

        [Fact]
        public void Retry_ShouldThrow_WhenAnalysisHasNotFailed()
        {
            var analysis = CreateAnalysis();

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Retry(CreatedAt.AddMinutes(5)));
        
        }


        [Fact]
        public void Retry_ShouldCreateNewAttempt()
        {
            var analysis = Analysis.CreateAnalysis(
                "https://example.com",
                "example.com",
                "hash",
                CreatedAt);

            analysis.Start(CreatedAt.AddMinutes(5));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(10));

            var retryAt = CreatedAt.AddMinutes(15);

            var newAttempt = analysis.Retry(retryAt);

            Assert.NotNull(newAttempt);
            Assert.Equal(analysis.IdAnalysis, newAttempt.AnalysisId);
            Assert.Equal(2, newAttempt.AttemptNumber);
            Assert.Equal(AnalysisStatus.Pending, newAttempt.Status);
            Assert.Equal(retryAt, newAttempt.CreatedAt);
        }

        [Fact]
        public void Retry_ShouldPreserveAnalysisIdentity()
        {
            var analysis = Analysis.CreateAnalysis(
                "https://example.com",
                "example.com",
                "hash",
                CreatedAt);

            var originalId = analysis.IdAnalysis;

            analysis.Start(CreatedAt.AddMinutes(5));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(10));

            analysis.Retry(CreatedAt.AddMinutes(15));

            Assert.Equal(originalId, analysis.IdAnalysis);
        }

        [Fact]
        public void Retry_ShouldRejectFourthAttempt()
        {
            var analysis = Analysis.CreateAnalysis(
                "https://example.com",
                "example.com",
                "hash",
                CreatedAt);

            analysis.Start(CreatedAt.AddMinutes(5));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(10));

            analysis.Retry(CreatedAt.AddMinutes(15));

            analysis.Start(CreatedAt.AddMinutes(20));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(25));

            analysis.Retry(CreatedAt.AddMinutes(30));

            analysis.Start(CreatedAt.AddMinutes(35));
            analysis.MarkAsFailed(CreatedAt.AddMinutes(40));

            Assert.Throws<InvalidOperationException>(() =>
                analysis.Retry(CreatedAt.AddMinutes(45)));
        }
    }
}

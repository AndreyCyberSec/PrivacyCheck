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
    public class AnalyzedPageTests
    {
        private readonly Guid _analysisAttemptId = Guid.NewGuid();

        private readonly DateTimeOffset _discoveredAt =
            new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        private AnalyzedPage CreatePage()
        {
            return AnalyzedPage.Create(
                _analysisAttemptId,
                "https://exemplo.com.br/privacidade",
                "https://exemplo.com.br/privacidade",
                1,
                _discoveredAt);
        }

        [Fact]
        public void Create_ShouldCreatePageSuccessfully()
        {
            // Arrange
            var url = "https://exemplo.com.br/privacidade";

            // Act
            var page = CreatePage();

            // Assert
            Assert.NotEqual(Guid.Empty, page.IdAnalyzedPage);
            Assert.Equal(_analysisAttemptId, page.AnalysisAttemptId);
            Assert.Equal(url, page.Url);
            Assert.Equal(url, page.NormalizedUrl);
            Assert.Equal(1, page.Depth);
            Assert.Equal(AnalyzedPageStatus.Pending, page.Status);
            Assert.Equal(_discoveredAt, page.DiscoveredAt);
        }

        [Fact]
        public void Create_ShouldRejectEmptyAnalysisAttemptId()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                AnalyzedPage.Create(
                    Guid.Empty,
                    "https://exemplo.com.br",
                    "https://exemplo.com.br",
                    0,
                    _discoveredAt));

            // Assert
            Assert.Equal("analysisAttemptId", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("endereco-invalido")]
        [InlineData("ftp://exemplo.com.br")]
        public void Create_ShouldRejectInvalidUrl(string url)
        {
            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalyzedPage.Create(
                    _analysisAttemptId,
                    url,
                    "https://exemplo.com.br",
                    0,
                    _discoveredAt));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("endereco-invalido")]
        [InlineData("ftp://exemplo.com.br")]
        public void Create_ShouldRejectInvalidNormalizedUrl(
            string normalizedUrl)
        {
            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalyzedPage.Create(
                    _analysisAttemptId,
                    "https://exemplo.com.br",
                    normalizedUrl,
                    0,
                    _discoveredAt));
        }

        [Fact]
        public void Create_ShouldRejectNegativeDepth()
        {
            // Act
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AnalyzedPage.Create(
                    _analysisAttemptId,
                    "https://exemplo.com.br",
                    "https://exemplo.com.br",
                    -1,
                    _discoveredAt));
        }

        [Fact]
        public void Start_ShouldChangeStatusToProcessing()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);

            // Act
            page.Start(startedAt);

            // Assert
            Assert.Equal(AnalyzedPageStatus.Processing, page.Status);
            Assert.Equal(startedAt, page.StartedAt);
        }

        [Fact]
        public void Start_ShouldRejectPageThatIsNotPending()
        {
            // Arrange
            var page = CreatePage();
            page.Start(_discoveredAt.AddMinutes(1));

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                page.Start(_discoveredAt.AddMinutes(2)));
        }

        [Fact]
        public void Start_ShouldRejectDateBeforeDiscovery()
        {
            // Arrange
            var page = CreatePage();

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.Start(_discoveredAt.AddMinutes(-1)));
        }

        [Fact]
        public void Complete_ShouldChangeStatusToCompleted()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);
            var analyzedAt = startedAt.AddMinutes(2);

            page.Start(startedAt);

            // Act
            page.Complete(
                200,
                "text/html",
                analyzedAt);

            // Assert
            Assert.Equal(AnalyzedPageStatus.Completed, page.Status);
            Assert.Equal(200, page.HttpStatusCode);
            Assert.Equal("text/html", page.ContentType);
            Assert.Equal(analyzedAt, page.AnalyzedAt);
        }

        [Fact]
        public void Complete_ShouldRejectPageThatIsNotProcessing()
        {
            // Arrange
            var page = CreatePage();

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                page.Complete(
                    200,
                    "text/html",
                    _discoveredAt.AddMinutes(1)));
        }

        [Theory]
        [InlineData(99)]
        [InlineData(600)]
        public void Complete_ShouldRejectInvalidHttpStatusCode(int statusCode)
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);

            page.Start(startedAt);

            // Act
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                page.Complete(
                    statusCode,
                    "text/html",
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void Complete_ShouldRejectContentTypeLongerThan200Characters()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);

            page.Start(startedAt);

            var contentType = new string('a', 201);

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.Complete(
                    200,
                    contentType,
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void MarkAsFailed_ShouldChangeStatusToFailed()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);
            var failedAt = startedAt.AddMinutes(2);

            page.Start(startedAt);

            // Act
            page.MarkAsFailed(
                "Falha ao acessar a página.",
                failedAt);

            // Assert
            Assert.Equal(AnalyzedPageStatus.Failed, page.Status);
            Assert.Equal(
                "Falha ao acessar a página.",
                page.FailureReason);
            Assert.Equal(failedAt, page.AnalyzedAt);
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectEmptyFailureReason()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);

            page.Start(startedAt);

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.MarkAsFailed(
                    " ",
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectFailureReasonLongerThan2000Characters()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(1);

            page.Start(startedAt);

            var reason = new string('a', 2001);

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.MarkAsFailed(
                    reason,
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void MarkAsSkipped_ShouldChangeStatusToSkipped()
        {
            // Arrange
            var page = CreatePage();
            var skippedAt = _discoveredAt.AddMinutes(1);

            // Act
            page.MarkAsSkipped(skippedAt);

            // Assert
            Assert.Equal(AnalyzedPageStatus.Skipped, page.Status);
            Assert.Equal(skippedAt, page.AnalyzedAt);
        }

        [Fact]
        public void MarkAsSkipped_ShouldRejectPageThatIsNotPending()
        {
            // Arrange
            var page = CreatePage();
            page.Start(_discoveredAt.AddMinutes(1));

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                page.MarkAsSkipped(_discoveredAt.AddMinutes(2)));
        }

        [Fact]
        public void MarkAsSkipped_ShouldRejectDateBeforeDiscovery()
        {
            // Arrange
            var page = CreatePage();

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.MarkAsSkipped(_discoveredAt.AddMinutes(-1)));
        }

        [Fact]
        public void Complete_ShouldRejectDateBeforeStart()
        {
            // Arrange
            var page = CreatePage();
            var startedAt = _discoveredAt.AddMinutes(2);

            page.Start(startedAt);

            // Act
            Assert.Throws<ArgumentException>(() =>
                page.Complete(
                    200,
                    "text/html",
                    _discoveredAt.AddMinutes(1)));
        }
    }
}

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
    public class ReportArtifactTests
    {
        private static readonly DateTime ValidCreatedAt =
            new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        private static ReportArtifact CreateValidArtifact()
        {
            return ReportArtifact.Create(
                Guid.NewGuid(),
                ReportArtifactFormat.Pdf,
                "privacy-report.pdf",
                ValidCreatedAt,
                ValidCreatedAt.AddDays(30));
        }

        private static ReportArtifact CreateGeneratingArtifact()
        {
            var artifact = CreateValidArtifact();
            artifact.StartGeneration(ValidCreatedAt.AddMinutes(1));
            return artifact;
        }

        [Fact]
        public void Create_WithValidData_ShouldCreatePendingArtifact()
        {
            var artifact = CreateValidArtifact();

            Assert.NotEqual(Guid.Empty, artifact.IdReportArtifact);
            Assert.NotEqual(Guid.Empty, artifact.AnalysisAttemptId);
            Assert.Equal(ReportArtifactFormat.Pdf, artifact.Format);
            Assert.Equal(ReportArtifactStatus.Pending, artifact.Status);
            Assert.Equal("privacy-report.pdf", artifact.FileName);
            Assert.Null(artifact.StorageKey);
            Assert.Null(artifact.FileSizeBytes);
            Assert.Null(artifact.Sha256Hash);
            Assert.Null(artifact.GeneratedAt);
        }

        [Fact]
        public void Create_WithEmptyAnalysisAttemptId_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.Empty,
                    ReportArtifactFormat.Pdf,
                    "report.pdf",
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("analysisAttemptId", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidFormat_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    (ReportArtifactFormat)999,
                    "report.pdf",
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("format", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithEmptyFileName_ShouldThrow(string? fileName)
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    fileName!,
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("fileName", exception.ParamName);
        }

        [Theory]
        [InlineData("../report.pdf")]
        [InlineData("folder/report.pdf")]
        [InlineData(@"folder\report.pdf")]
        [InlineData("..")]
        public void Create_WithPathInFileName_ShouldThrow(string fileName)
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    fileName,
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("fileName", exception.ParamName);
        }

        [Fact]
        public void Create_WithFileNameAboveMaximumLength_ShouldThrow()
        {
            var fileName = new string('a', 252) + ".pdf";

            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    fileName,
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("fileName", exception.ParamName);
        }

        [Fact]
        public void Create_WithPdfWithoutPdfExtension_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    "report.txt",
                    ValidCreatedAt,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("fileName", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultCreatedAt_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    "report.pdf",
                    default,
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("createdAt", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidExpiration_ShouldThrow()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                ReportArtifact.Create(
                    Guid.NewGuid(),
                    ReportArtifactFormat.Pdf,
                    "report.pdf",
                    ValidCreatedAt,
                    ValidCreatedAt));

            Assert.Equal("expiresAt", exception.ParamName);
        }

        [Fact]
        public void StartGeneration_ShouldChangeStatusToGenerating()
        {
            var artifact = CreateValidArtifact();
            var startedAt = ValidCreatedAt.AddMinutes(1);

            artifact.StartGeneration(startedAt);

            Assert.Equal(ReportArtifactStatus.Generating, artifact.Status);
            Assert.Equal(startedAt, artifact.StartedAt);
        }

        [Fact]
        public void StartGeneration_WhenNotPending_ShouldThrow()
        {
            var artifact = CreateGeneratingArtifact();

            Assert.Throws<InvalidOperationException>(() =>
                artifact.StartGeneration(ValidCreatedAt.AddMinutes(2)));
        }

        [Fact]
        public void StartGeneration_AfterExpiration_ShouldThrow()
        {
            var artifact = CreateValidArtifact();

            Assert.Throws<InvalidOperationException>(() =>
                artifact.StartGeneration(ValidCreatedAt.AddDays(30)));
        }

        [Fact]
        public void Complete_ShouldStoreFileMetadataAndChangeStatus()
        {
            var artifact = CreateGeneratingArtifact();
            var generatedAt = ValidCreatedAt.AddMinutes(2);
            var hash = new string('A', 64);

            artifact.Complete(
                "reports/attempt-1/report.pdf",
                1024,
                hash,
                generatedAt);

            Assert.Equal(ReportArtifactStatus.Completed, artifact.Status);
            Assert.Equal("reports/attempt-1/report.pdf", artifact.StorageKey);
            Assert.Equal(1024, artifact.FileSizeBytes);
            Assert.Equal(hash.ToLowerInvariant(), artifact.Sha256Hash);
            Assert.Equal(generatedAt, artifact.GeneratedAt);
        }

        [Fact]
        public void Complete_WhenNotGenerating_ShouldThrow()
        {
            var artifact = CreateValidArtifact();

            Assert.Throws<InvalidOperationException>(() =>
                artifact.Complete(
                    "reports/report.pdf",
                    1024,
                    new string('a', 64),
                    ValidCreatedAt.AddMinutes(1)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("../report.pdf")]
        [InlineData("/reports/report.pdf")]
        [InlineData(@"reports\report.pdf")]
        [InlineData("reports/../report.pdf")]
        public void Complete_WithUnsafeStorageKey_ShouldThrow(string storageKey)
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.Complete(
                    storageKey,
                    1024,
                    new string('a', 64),
                    ValidCreatedAt.AddMinutes(2)));

            Assert.Equal("storageKey", exception.ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Complete_WithInvalidFileSize_ShouldThrow(long size)
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.Complete(
                    "reports/report.pdf",
                    size,
                    new string('a', 64),
                    ValidCreatedAt.AddMinutes(2)));

            Assert.Equal("fileSizeBytes", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("invalid-hash")]
        [InlineData("aaaaaaaaaaaaaaaa")]
        public void Complete_WithInvalidHash_ShouldThrow(string hash)
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.Complete(
                    "reports/report.pdf",
                    1024,
                    hash,
                    ValidCreatedAt.AddMinutes(2)));

            Assert.Equal("sha256Hash", exception.ParamName);
        }

        [Fact]
        public void Complete_WithGeneratedAtAfterExpiration_ShouldThrow()
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.Complete(
                    "reports/report.pdf",
                    1024,
                    new string('a', 64),
                    ValidCreatedAt.AddDays(30)));

            Assert.Equal("generatedAt", exception.ParamName);
        }

        [Fact]
        public void MarkAsFailed_ShouldPreserveFailureInformation()
        {
            var artifact = CreateGeneratingArtifact();
            var failedAt = ValidCreatedAt.AddMinutes(2);

            artifact.MarkAsFailed(
                "StorageUnavailable",
                "Não foi possível gerar o relatório.",
                failedAt);

            Assert.Equal(ReportArtifactStatus.Failed, artifact.Status);
            Assert.Equal("StorageUnavailable", artifact.FailureReason);
            Assert.Equal(
                "Não foi possível gerar o relatório.",
                artifact.FailureMessage);
            Assert.Equal(failedAt, artifact.FailedAt);
        }

        [Fact]
        public void MarkAsFailed_FromPending_ShouldBeAllowed()
        {
            var artifact = CreateValidArtifact();

            artifact.MarkAsFailed(
                "GenerationCancelled",
                "A geração não pôde ser concluída.",
                ValidCreatedAt.AddMinutes(1));

            Assert.Equal(ReportArtifactStatus.Failed, artifact.Status);
        }

        [Fact]
        public void MarkAsFailed_WithEmptyReason_ShouldThrow()
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.MarkAsFailed(
                    " ",
                    "Falha na geração.",
                    ValidCreatedAt.AddMinutes(2)));

            Assert.Equal("failureReason", exception.ParamName);
        }

        [Fact]
        public void MarkAsFailed_WithEmptyMessage_ShouldThrow()
        {
            var artifact = CreateGeneratingArtifact();

            var exception = Assert.Throws<ArgumentException>(() =>
                artifact.MarkAsFailed(
                    "StorageUnavailable",
                    " ",
                    ValidCreatedAt.AddMinutes(2)));

            Assert.Equal("failureMessage", exception.ParamName);
        }

        [Fact]
        public void MarkAsFailed_AfterCompletion_ShouldThrow()
        {
            var artifact = CreateGeneratingArtifact();

            artifact.Complete(
                "reports/report.pdf",
                1024,
                new string('a', 64),
                ValidCreatedAt.AddMinutes(2));

            Assert.Throws<InvalidOperationException>(() =>
                artifact.MarkAsFailed(
                    "Error",
                    "Falha.",
                    ValidCreatedAt.AddMinutes(3)));
        }

        [Fact]
        public void Create_ShouldGenerateUniqueIds()
        {
            var first = CreateValidArtifact();
            var second = CreateValidArtifact();

            Assert.NotEqual(
                first.IdReportArtifact,
                second.IdReportArtifact);
        }
    }
}

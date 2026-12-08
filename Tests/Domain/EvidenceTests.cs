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
    public class EvidenceTests
    {
        private readonly Guid _findingId = Guid.NewGuid();

        private readonly DateTime _collectedAt =
            new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        private Evidence CreateValidEvidence(
            EvidenceType type = EvidenceType.Text,
            string content = "Trecho relevante da política de privacidade.",
            string? sourceUrl = "https://example.com/privacy",
            string? description = "Evidência coletada durante a análise.")
        {
            return Evidence.Create(
                _findingId,
                type,
                content,
                _collectedAt,
                sourceUrl,
                description);
        }

        [Fact]
        public void Create_WithValidData_ShouldCreateEvidence()
        {
            // Act
            var evidence = CreateValidEvidence();

            // Assert
            Assert.NotEqual(Guid.Empty, evidence.IdEvidence);
            Assert.Equal(_findingId, evidence.FindingId);
            Assert.Equal(EvidenceType.Text, evidence.Type);
            Assert.Equal(
                "https://example.com/privacy",
                evidence.SourceUrl);
            Assert.Equal(
                "Trecho relevante da política de privacidade.",
                evidence.Content);
            Assert.Equal(
                "Evidência coletada durante a análise.",
                evidence.Description);
            Assert.Equal(_collectedAt, evidence.CollectedAt);
        }

        [Fact]
        public void Create_WithoutSourceUrl_ShouldAllowNullUrl()
        {
            // Act
            var evidence = CreateValidEvidence(sourceUrl: null);

            // Assert
            Assert.Null(evidence.SourceUrl);
        }

        [Fact]
        public void Create_WithEmptyFindingId_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    Guid.Empty,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    _collectedAt));

            // Assert
            Assert.Equal("findingId", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidType_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    (EvidenceType)999,
                    "Conteúdo da evidência.",
                    _collectedAt));

            // Assert
            Assert.Equal("type", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithInvalidContent_ShouldThrowException(
            string? content)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    content!,
                    _collectedAt));

            // Assert
            Assert.Equal("content", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultDate_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    default));

            // Assert
            Assert.Equal("collectedAt", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithInvalidSourceUrl_ShouldThrowException(
            string sourceUrl)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    _collectedAt,
                    sourceUrl));

            // Assert
            Assert.Equal("sourceUrl", exception.ParamName);
        }

        [Theory]
        [InlineData("example.com")]
        [InlineData("ftp://example.com/file")]
        [InlineData("javascript:alert(1)")]
        [InlineData("file:///document.txt")]
        public void Create_WithUnsupportedSourceUrl_ShouldThrowException(
            string sourceUrl)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    _collectedAt,
                    sourceUrl));

            // Assert
            Assert.Equal("sourceUrl", exception.ParamName);
        }

        [Theory]
        [InlineData("http://example.com")]
        [InlineData("https://example.com/privacy")]
        public void Create_WithValidSourceUrl_ShouldSucceed(
            string sourceUrl)
        {
            // Act
            var evidence = CreateValidEvidence(sourceUrl: sourceUrl);

            // Assert
            Assert.Equal(sourceUrl, evidence.SourceUrl);
        }

        [Fact]
        public void Create_WithSourceUrlExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var sourceUrl = "https://example.com/" +
                new string('a', 2040);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    _collectedAt,
                    sourceUrl));

            // Assert
            Assert.Equal("sourceUrl", exception.ParamName);
        }

        [Fact]
        public void Create_WithDescriptionExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var description = new string('A', 501);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    "Conteúdo da evidência.",
                    _collectedAt,
                    description: description));

            // Assert
            Assert.Equal("description", exception.ParamName);
        }

        [Fact]
        public void Create_WithEmptyDescription_ShouldSetNull()
        {
            // Act
            var evidence = CreateValidEvidence(description: "   ");

            // Assert
            Assert.Null(evidence.Description);
        }

        [Fact]
        public void Create_WithTextContentExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var content = new string('A', 4001);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Text,
                    content,
                    _collectedAt));

            // Assert
            Assert.Equal("content", exception.ParamName);
        }

        [Fact]
        public void Create_WithLinkContentExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var content = new string('A', 4001);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    EvidenceType.Link,
                    content,
                    _collectedAt));

            // Assert
            Assert.Equal("content", exception.ParamName);
        }

        [Theory]
        [InlineData(EvidenceType.HtmlElement)]
        [InlineData(EvidenceType.Metadata)]
        [InlineData(EvidenceType.HttpHeader)]
        [InlineData(EvidenceType.Cookie)]
        [InlineData(EvidenceType.Script)]
        public void Create_WithTechnicalContentWithinLimit_ShouldSucceed(
            EvidenceType type)
        {
            // Arrange
            var content = new string('A', 10000);

            // Act
            var evidence = CreateValidEvidence(
                type: type,
                content: content);

            // Assert
            Assert.Equal(10000, evidence.Content.Length);
        }

        [Theory]
        [InlineData(EvidenceType.HtmlElement)]
        [InlineData(EvidenceType.Metadata)]
        [InlineData(EvidenceType.HttpHeader)]
        [InlineData(EvidenceType.Cookie)]
        [InlineData(EvidenceType.Script)]
        public void Create_WithTechnicalContentExceedingLimit_ShouldThrowException(
            EvidenceType type)
        {
            // Arrange
            var content = new string('A', 10001);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Evidence.Create(
                    _findingId,
                    type,
                    content,
                    _collectedAt));

            // Assert
            Assert.Equal("content", exception.ParamName);
        }

        [Fact]
        public void Create_ShouldPreserveContentFormatting()
        {
            // Arrange
            var content = "  Linha 1\r\n    Linha 2\r\nLinha 3  ";

            // Act
            var evidence = CreateValidEvidence(content: content);

            // Assert
            Assert.Equal(content, evidence.Content);
        }

        [Fact]
        public void Create_ShouldGenerateUniqueIds()
        {
            // Act
            var firstEvidence = CreateValidEvidence();
            var secondEvidence = CreateValidEvidence();

            // Assert
            Assert.NotEqual(
                firstEvidence.IdEvidence,
                secondEvidence.IdEvidence);
        }
    }
}

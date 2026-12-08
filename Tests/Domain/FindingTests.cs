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
    public class FindingTests
    {
        private readonly Guid _analysisAttemptId =
           Guid.NewGuid();

        private readonly Guid _analyzedPageId =
            Guid.NewGuid();

        private readonly DateTime _createdAt =
            new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        private Finding CreateValidFinding(
            Guid? analyzedPageId = null)
        {
            return Finding.Create(
                _analysisAttemptId,
                analyzedPageId,
                FindingCode.PrivacyPolicyFound,
                " Política de Privacidade ",
                " Política de privacidade identificada no site. ",
                FindingStatus.Identified,
                _createdAt);
        }

        [Fact]
        public void Create_WithValidData_ShouldCreateFinding()
        {
            // Act
            var finding = CreateValidFinding(_analyzedPageId);

            // Assert
            Assert.NotEqual(Guid.Empty, finding.IdFinding);
            Assert.Equal(_analysisAttemptId, finding.AnalysisAttemptId);
            Assert.Equal(_analyzedPageId, finding.AnalyzedPageId);
            Assert.Equal(FindingCode.PrivacyPolicyFound, finding.Code);
            Assert.Equal(FindingCategory.PrivacyPolicy, finding.Category);
            Assert.Equal("Política de Privacidade", finding.Title);
            Assert.Equal(
                "Política de privacidade identificada no site.",
                finding.Description);
            Assert.Equal(FindingStatus.Identified, finding.Status);
            Assert.Equal(_createdAt, finding.CreatedAt);
        }

        [Fact]
        public void Create_WithoutAnalyzedPage_ShouldAllowNullPageId()
        {
            // Act
            var finding = CreateValidFinding();

            // Assert
            Assert.Null(finding.AnalyzedPageId);
        }

        [Fact]
        public void Create_WithEmptyAnalysisAttemptId_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    Guid.Empty,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    "Política de Privacidade",
                    "Política identificada.",
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("analysisAttemptId", exception.ParamName);
        }

        [Fact]
        public void Create_WithEmptyAnalyzedPageId_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    Guid.Empty,
                    FindingCode.PrivacyPolicyFound,
                    "Política de Privacidade",
                    "Política identificada.",
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("analyzedPageId", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidCode_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    (FindingCode)999,
                    "Indicador",
                    "Descrição do indicador.",
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("code", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidStatus_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    "Indicador",
                    "Descrição do indicador.",
                    (FindingStatus)999,
                    _createdAt));

            // Assert
            Assert.Equal("status", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithInvalidTitle_ShouldThrowException(
            string? title)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    title!,
                    "Descrição do indicador.",
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("title", exception.ParamName);
        }

        [Fact]
        public void Create_WithTitleExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var title = new string('A', 151);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    title,
                    "Descrição do indicador.",
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("title", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithInvalidDescription_ShouldThrowException(
            string? description)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    "Indicador",
                    description!,
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("description", exception.ParamName);
        }

        [Fact]
        public void Create_WithDescriptionExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var description = new string('A', 2001);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    "Indicador",
                    description,
                    FindingStatus.Identified,
                    _createdAt));

            // Assert
            Assert.Equal("description", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultDate_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                Finding.Create(
                    _analysisAttemptId,
                    null,
                    FindingCode.PrivacyPolicyFound,
                    "Indicador",
                    "Descrição do indicador.",
                    FindingStatus.Identified,
                    default));

            // Assert
            Assert.Equal("createdAt", exception.ParamName);
        }

        [Theory]
        [InlineData(
            FindingCode.PrivacyPolicyFound,
            FindingCategory.PrivacyPolicy)]
        [InlineData(
            FindingCode.CookiePolicyFound,
            FindingCategory.CookiePolicy)]
        [InlineData(
            FindingCode.DataCollectionIdentified,
            FindingCategory.DataCollection)]
        [InlineData(
            FindingCode.DataPurposeIdentified,
            FindingCategory.DataPurpose)]
        [InlineData(
            FindingCode.DataSharingIdentified,
            FindingCategory.DataSharing)]
        [InlineData(
            FindingCode.DataDeletionInformationFound,
            FindingCategory.DataDeletion)]
        [InlineData(
            FindingCode.UserRightsInformationFound,
            FindingCategory.UserRights)]
        [InlineData(
            FindingCode.SecurityMechanismIdentified,
            FindingCategory.Security)]
        [InlineData(
            FindingCode.ThirdPartyIdentified,
            FindingCategory.ThirdParty)]
        public void Create_ShouldAssignCorrectCategory(
            FindingCode code,
            FindingCategory expectedCategory)
        {
            // Act
            var finding = Finding.Create(
                _analysisAttemptId,
                null,
                code,
                "Indicador",
                "Descrição do indicador.",
                FindingStatus.Identified,
                _createdAt);

            // Assert
            Assert.Equal(expectedCategory, finding.Category);
        }

        [Fact]
        public void Create_ShouldTrimTitleAndDescription()
        {
            // Act
            var finding = CreateValidFinding();

            // Assert
            Assert.Equal("Política de Privacidade", finding.Title);
            Assert.Equal(
                "Política de privacidade identificada no site.",
                finding.Description);
        }
    }
}

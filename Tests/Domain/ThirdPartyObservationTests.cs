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
    public class ThirdPartyObservationTests
    {
        private static ThirdPartyObservation CreateValidObservation()
        {
            return ThirdPartyObservation.Create(
                analyzedPageId: Guid.NewGuid(),
                domain: "analytics.example.com",
                type: ThirdPartyType.Analytics,
                method: ThirdPartyObservationMethod.NetworkRequest,
                observedAt: DateTime.UtcNow);
        }

        [Fact]
        public void Create_WithValidData_ShouldCreateSuccessfully()
        {
            // Arrange
            var pageId = Guid.NewGuid();
            var observedAt = DateTime.UtcNow;

            // Act
            var observation = ThirdPartyObservation.Create(
                pageId,
                "analytics.example.com",
                ThirdPartyType.Analytics,
                ThirdPartyObservationMethod.NetworkRequest,
                observedAt);

            // Assert
            Assert.NotEqual(Guid.Empty, observation.IdThirdPartyObservation);
            Assert.Equal(pageId, observation.AnalyzedPageId);
            Assert.Equal("analytics.example.com", observation.Domain);
            Assert.Equal(ThirdPartyType.Analytics, observation.Type);
            Assert.Equal(
                ThirdPartyObservationMethod.NetworkRequest,
                observation.Method);
            Assert.Equal(observedAt, observation.ObservedAt);
        }

        [Fact]
        public void Create_WithEmptyAnalyzedPageId_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.Empty,
                    "analytics.example.com",
                    ThirdPartyType.Analytics,
                    ThirdPartyObservationMethod.Script,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("analyzedPageId", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithEmptyDomain_ShouldThrowArgumentException(
            string? domain)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    domain!,
                    ThirdPartyType.Analytics,
                    ThirdPartyObservationMethod.Script,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("domain", exception.ParamName);
        }

        [Fact]
        public void Create_WithDomainAboveMaximumLength_ShouldThrowArgumentException()
        {
            // Arrange
            var domain = new string('a', 254);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    domain,
                    ThirdPartyType.Analytics,
                    ThirdPartyObservationMethod.Script,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("domain", exception.ParamName);
        }

        [Theory]
        [InlineData("https://example.com")]
        [InlineData("example.com/path")]
        [InlineData("example.com?token=123")]
        [InlineData("invalid domain")]
        public void Create_WithInvalidDomain_ShouldThrowArgumentException(
            string domain)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    domain,
                    ThirdPartyType.Analytics,
                    ThirdPartyObservationMethod.Script,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("domain", exception.ParamName);
        }

        [Fact]
        public void Create_ShouldNormalizeDomain()
        {
            // Act
            var observation = ThirdPartyObservation.Create(
                Guid.NewGuid(),
                "  WWW.EXAMPLE.COM.  ",
                ThirdPartyType.Analytics,
                ThirdPartyObservationMethod.Script,
                DateTime.UtcNow);

            // Assert
            Assert.Equal("www.example.com", observation.Domain);
        }

        [Fact]
        public void Create_WithInvalidType_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    "example.com",
                    (ThirdPartyType)999,
                    ThirdPartyObservationMethod.Script,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("type", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidMethod_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    "example.com",
                    ThirdPartyType.Analytics,
                    (ThirdPartyObservationMethod)999,
                    DateTime.UtcNow));

            // Assert
            Assert.Equal("method", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultObservedAt_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                ThirdPartyObservation.Create(
                    Guid.NewGuid(),
                    "example.com",
                    ThirdPartyType.Analytics,
                    ThirdPartyObservationMethod.Script,
                    default));

            // Assert
            Assert.Equal("observedAt", exception.ParamName);
        }

        [Theory]
        [InlineData(ThirdPartyType.Unknown)]
        [InlineData(ThirdPartyType.Analytics)]
        [InlineData(ThirdPartyType.Advertising)]
        [InlineData(ThirdPartyType.Infrastructure)]
        [InlineData(ThirdPartyType.Security)]
        [InlineData(ThirdPartyType.Captcha)]
        [InlineData(ThirdPartyType.Payment)]
        [InlineData(ThirdPartyType.SocialMedia)]
        [InlineData(ThirdPartyType.TagManager)]
        [InlineData(ThirdPartyType.CustomerSupport)]
        [InlineData(ThirdPartyType.Media)]
        [InlineData(ThirdPartyType.Fonts)]
        [InlineData(ThirdPartyType.Other)]
        public void Create_WithValidType_ShouldCreateSuccessfully(
            ThirdPartyType type)
        {
            // Act
            var observation = ThirdPartyObservation.Create(
                Guid.NewGuid(),
                "example.com",
                type,
                ThirdPartyObservationMethod.Script,
                DateTime.UtcNow);

            // Assert
            Assert.Equal(type, observation.Type);
        }

        [Theory]
        [InlineData(ThirdPartyObservationMethod.Script)]
        [InlineData(ThirdPartyObservationMethod.NetworkRequest)]
        [InlineData(ThirdPartyObservationMethod.Iframe)]
        [InlineData(ThirdPartyObservationMethod.ExternalLink)]
        [InlineData(ThirdPartyObservationMethod.HttpHeader)]
        public void Create_WithValidMethod_ShouldCreateSuccessfully(
            ThirdPartyObservationMethod method)
        {
            // Act
            var observation = ThirdPartyObservation.Create(
                Guid.NewGuid(),
                "example.com",
                ThirdPartyType.Other,
                method,
                DateTime.UtcNow);

            // Assert
            Assert.Equal(method, observation.Method);
        }

        [Fact]
        public void Create_ShouldGenerateUniqueIds()
        {
            // Arrange
            var first = CreateValidObservation();
            var second = CreateValidObservation();

            // Assert
            Assert.NotEqual(
                first.IdThirdPartyObservation,
                second.IdThirdPartyObservation);
        }

        [Fact]
        public void Create_WithIpAddress_ShouldCreateSuccessfully()
        {
            // Act
            var observation = ThirdPartyObservation.Create(
                Guid.NewGuid(),
                "192.0.2.10",
                ThirdPartyType.Infrastructure,
                ThirdPartyObservationMethod.NetworkRequest,
                DateTime.UtcNow);

            // Assert
            Assert.Equal("192.0.2.10", observation.Domain);
        }
    }
}

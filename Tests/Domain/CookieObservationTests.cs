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
    public class CookieObservationTests
    {
        private readonly Guid _analyzedPageId = Guid.NewGuid();

        private readonly DateTime _observedAt =
            new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        private CookieObservation CreateValidSessionCookie(
            string name = "session_id",
            string? domain = "example.com",
            string? path = "/",
            bool isSecure = true,
            bool isHttpOnly = true,
            CookieSameSite sameSite = CookieSameSite.Lax)
        {
            return CookieObservation.Create(
                _analyzedPageId,
                name,
                _observedAt,
                domain,
                path,
                null,
                isSecure,
                isHttpOnly,
                sameSite,
                true);
        }

        private CookieObservation CreateValidPersistentCookie(
            DateTime? expiresAt = null)
        {
            return CookieObservation.Create(
                _analyzedPageId,
                "preference",
                _observedAt,
                "example.com",
                "/",
                expiresAt ?? _observedAt.AddDays(30),
                true,
                false,
                CookieSameSite.Strict,
                false);
        }

        [Fact]
        public void Create_WithValidSessionCookie_ShouldCreateObservation()
        {
            // Act
            var cookie = CreateValidSessionCookie();

            // Assert
            Assert.NotEqual(Guid.Empty, cookie.IdCookieObservation);
            Assert.Equal(_analyzedPageId, cookie.AnalyzedPageId);
            Assert.Equal("session_id", cookie.Name);
            Assert.Equal("example.com", cookie.Domain);
            Assert.Equal("/", cookie.Path);
            Assert.Null(cookie.ExpiresAt);
            Assert.True(cookie.IsSecure);
            Assert.True(cookie.IsHttpOnly);
            Assert.Equal(CookieSameSite.Lax, cookie.SameSite);
            Assert.True(cookie.IsSessionCookie);
            Assert.Equal(_observedAt, cookie.ObservedAt);
        }

        [Fact]
        public void Create_WithValidPersistentCookie_ShouldCreateObservation()
        {
            // Act
            var cookie = CreateValidPersistentCookie();

            // Assert
            Assert.Equal("preference", cookie.Name);
            Assert.False(cookie.IsSessionCookie);
            Assert.NotNull(cookie.ExpiresAt);
            Assert.Equal(
                _observedAt.AddDays(30),
                cookie.ExpiresAt);
        }

        [Fact]
        public void Create_WithEmptyAnalyzedPageId_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    Guid.Empty,
                    "session_id",
                    _observedAt));

            // Assert
            Assert.Equal("analyzedPageId", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithInvalidName_ShouldThrowException(
            string? name)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    name!,
                    _observedAt));

            // Assert
            Assert.Equal("name", exception.ParamName);
        }

        [Fact]
        public void Create_WithNameExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var name = new string('A', 257);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    name,
                    _observedAt));

            // Assert
            Assert.Equal("name", exception.ParamName);
        }

        [Fact]
        public void Create_WithDomainExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var domain = new string('a', 254);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "session_id",
                    _observedAt,
                    domain));

            // Assert
            Assert.Equal("domain", exception.ParamName);
        }

        [Fact]
        public void Create_WithPathExceedingLimit_ShouldThrowException()
        {
            // Arrange
            var path = "/" + new string('a', 2048);

            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "session_id",
                    _observedAt,
                    path: path));

            // Assert
            Assert.Equal("path", exception.ParamName);
        }

        [Fact]
        public void Create_WithInvalidSameSite_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "session_id",
                    _observedAt,
                    sameSite: (CookieSameSite)999));

            // Assert
            Assert.Equal("sameSite", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultObservedAt_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "session_id",
                    default));

            // Assert
            Assert.Equal("observedAt", exception.ParamName);
        }

        [Fact]
        public void Create_WithDefaultExpiresAt_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "preference",
                    _observedAt,
                    expiresAt: default(DateTime),
                    isSessionCookie: false));

            // Assert
            Assert.Equal("expiresAt", exception.ParamName);
        }

        [Fact]
        public void Create_SessionCookieWithExpiration_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "session_id",
                    _observedAt,
                    expiresAt: _observedAt.AddDays(30),
                    isSessionCookie: true));

            // Assert
            Assert.Equal("expiresAt", exception.ParamName);
        }

        [Fact]
        public void Create_PersistentCookieWithoutExpiration_ShouldThrowException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    _analyzedPageId,
                    "preference",
                    _observedAt,
                    isSessionCookie: false));

            // Assert
            Assert.Equal("expiresAt", exception.ParamName);
        }

        [Fact]
        public void Create_WithNullDomain_ShouldAllowNullDomain()
        {
            // Act
            var cookie = CreateValidSessionCookie(domain: null);

            // Assert
            Assert.Null(cookie.Domain);
        }

        [Fact]
        public void Create_WithNullPath_ShouldAllowNullPath()
        {
            // Act
            var cookie = CreateValidSessionCookie(path: null);

            // Assert
            Assert.Null(cookie.Path);
        }

        [Fact]
        public void Create_WithWhitespaceDomain_ShouldSetNull()
        {
            // Act
            var cookie = CreateValidSessionCookie(domain: "   ");

            // Assert
            Assert.Null(cookie.Domain);
        }

        [Fact]
        public void Create_WithWhitespacePath_ShouldSetNull()
        {
            // Act
            var cookie = CreateValidSessionCookie(path: "   ");

            // Assert
            Assert.Null(cookie.Path);
        }

        [Fact]
        public void Create_ShouldTrimName()
        {
            // Act
            var cookie = CreateValidSessionCookie(name: " session_id ");

            // Assert
            Assert.Equal("session_id", cookie.Name);
        }

        [Theory]
        [InlineData(CookieSameSite.Unspecified)]
        [InlineData(CookieSameSite.Strict)]
        [InlineData(CookieSameSite.Lax)]
        [InlineData(CookieSameSite.None)]
        public void Create_ShouldAcceptValidSameSiteValues(
            CookieSameSite sameSite)
        {
            // Act
            var cookie = CookieObservation.Create(
                _analyzedPageId,
                "session_id",
                _observedAt,
                sameSite: sameSite);

            // Assert
            Assert.Equal(sameSite, cookie.SameSite);
        }

        [Fact]
        public void Create_ShouldPreserveSecurityAttributes()
        {
            // Act
            var cookie = CookieObservation.Create(
                _analyzedPageId,
                "session_id",
                _observedAt,
                isSecure: true,
                isHttpOnly: false);

            // Assert
            Assert.True(cookie.IsSecure);
            Assert.False(cookie.IsHttpOnly);
        }

        [Fact]
        public void Create_ShouldGenerateUniqueIds()
        {
            // Act
            var firstCookie = CreateValidSessionCookie();
            var secondCookie = CreateValidSessionCookie();

            // Assert
            Assert.NotEqual(
                firstCookie.IdCookieObservation,
                secondCookie.IdCookieObservation);
        }


        [Fact]
        public void Create_PersistentCookieWithMaxAge_ShouldCreateSuccessfully()
        {
            // Arrange
            var analyzedPageId = Guid.NewGuid();
            var observedAt = DateTime.UtcNow;

            // Act
            var cookie = CookieObservation.Create(
                analyzedPageId: analyzedPageId,
                name: "persistent_cookie",
                observedAt: observedAt,
                isSessionCookie: false,
                maxAgeSeconds: 3600);

            // Assert
            Assert.Equal(3600, cookie.MaxAgeSeconds);
            Assert.Null(cookie.ExpiresAt);
            Assert.False(cookie.IsSessionCookie);
        }

        [Fact]
        public void Create_PersistentCookieWithExpiresAndMaxAge_ShouldPreserveBoth()
        {
            // Arrange
            var expiresAt = DateTime.UtcNow.AddDays(7);

            // Act
            var cookie = CookieObservation.Create(
                analyzedPageId: Guid.NewGuid(),
                name: "persistent_cookie",
                observedAt: DateTime.UtcNow,
                expiresAt: expiresAt,
                isSessionCookie: false,
                maxAgeSeconds: 3600);

            // Assert
            Assert.Equal(expiresAt, cookie.ExpiresAt);
            Assert.Equal(3600, cookie.MaxAgeSeconds);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-3600)]
        public void Create_WithInvalidMaxAge_ShouldThrowArgumentException(
            long maxAgeSeconds)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    analyzedPageId: Guid.NewGuid(),
                    name: "test_cookie",
                    observedAt: DateTime.UtcNow,
                    isSessionCookie: false,
                    maxAgeSeconds: maxAgeSeconds));

            // Assert
            Assert.Equal("maxAgeSeconds", exception.ParamName);
        }

        [Fact]
        public void Create_SessionCookieWithMaxAge_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    analyzedPageId: Guid.NewGuid(),
                    name: "session_cookie",
                    observedAt: DateTime.UtcNow,
                    isSessionCookie: true,
                    maxAgeSeconds: 3600));

            // Assert
            Assert.Equal("expiresAt", exception.ParamName);
        }

        [Fact]
        public void Create_PersistentCookieWithoutExpiresOrMaxAge_ShouldThrowArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                CookieObservation.Create(
                    analyzedPageId: Guid.NewGuid(),
                    name: "persistent_cookie",
                    observedAt: DateTime.UtcNow,
                    isSessionCookie: false));

            // Assert
            Assert.Equal("expiresAt", exception.ParamName);
        }

    }
}

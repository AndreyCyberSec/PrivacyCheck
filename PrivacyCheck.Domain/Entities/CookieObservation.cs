using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class CookieObservation
    {
        public Guid IdCookieObservation { get; private set; }
        public Guid AnalyzedPageId { get; private set; }

        public string Name { get; private set; } = string.Empty;
        public string? Domain { get; private set; }
        public string? Path { get; private set; }

        public DateTime? ExpiresAt { get; private set; }
        public long? MaxAgeSeconds { get; private set; }

        public bool IsSecure { get; private set; }
        public bool IsHttpOnly { get; private set; }

        public CookieSameSite SameSite { get; private set; }

        public bool IsSessionCookie { get; private set; }
        public DateTime ObservedAt { get; private set; }

        public AnalyzedPage AnalyzedPage { get; private set; } = null!;

        protected CookieObservation() { }

        private CookieObservation(
            Guid analyzedPageId,
            string name,
            string? domain,
            string? path,
            DateTime? expiresAt,
            long? maxAgeSeconds,
            bool isSecure,
            bool isHttpOnly,
            CookieSameSite sameSite,
            bool isSessionCookie,
            DateTime observedAt)
        {
            IdCookieObservation = Guid.NewGuid();
            AnalyzedPageId = analyzedPageId;
            Name = name;
            Domain = domain;
            Path = path;
            ExpiresAt = expiresAt;
            MaxAgeSeconds = maxAgeSeconds;
            IsSecure = isSecure;
            IsHttpOnly = isHttpOnly;
            SameSite = sameSite;
            IsSessionCookie = isSessionCookie;
            ObservedAt = observedAt;
        }

        public static CookieObservation Create(
            Guid analyzedPageId,
            string name,
            DateTime observedAt,
            string? domain = null,
            string? path = null,
            DateTime? expiresAt = null,
            bool isSecure = false,
            bool isHttpOnly = false,
            CookieSameSite sameSite = CookieSameSite.Unspecified,
            bool isSessionCookie = true,
            long? maxAgeSeconds = null)
        {
            if (analyzedPageId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da página analisada é obrigatório.",
                    nameof(analyzedPageId));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "O nome do cookie é obrigatório.",
                    nameof(name));

            name = name.Trim();

            if (name.Length > 256)
                throw new ArgumentException(
                    $"O nome deve possuir no máximo 256 caracteres.",
                    nameof(name));

            if (domain != null)
            {
                domain = domain.Trim();

                if (string.IsNullOrWhiteSpace(domain))
                    domain = null;
                else if (domain.Length > 253)
                    throw new ArgumentException(
                        $"O domínio deve possuir no máximo 253 caracteres.",
                        nameof(domain));
            }

            if (path != null)
            {
                path = path.Trim();

                if (string.IsNullOrWhiteSpace(path))
                    path = null;
                else if (path.Length > 2048)
                    throw new ArgumentException(
                        $"O caminho deve possuir no máximo 2048 caracteres.",
                        nameof(path));
            }

            if (!Enum.IsDefined(typeof(CookieSameSite), sameSite))
                throw new ArgumentException(
                    "O valor SameSite informado é inválido.",
                    nameof(sameSite));

            if (observedAt == default)
                throw new ArgumentException(
                    "A data da observação é obrigatória.",
                    nameof(observedAt));

            if (expiresAt.HasValue && expiresAt.Value == default)
                throw new ArgumentException(
                    "A data de expiração informada é inválida.",
                    nameof(expiresAt));

            if (maxAgeSeconds.HasValue && maxAgeSeconds.Value <= 0)
                throw new ArgumentException(
                    "O tempo de duração do cookie deve ser maior que zero.",
                    nameof(maxAgeSeconds));

            if (isSessionCookie &&
                (expiresAt.HasValue || maxAgeSeconds.HasValue))
                throw new ArgumentException(
                    "Um cookie de sessão não deve possuir atributos de expiração persistente.",
                    nameof(expiresAt));

            if (!isSessionCookie &&
                !expiresAt.HasValue &&
                !maxAgeSeconds.HasValue)
                throw new ArgumentException(
                    "Um cookie persistente deve possuir Expires ou Max-Age.",
                    nameof(expiresAt));

            return new CookieObservation(
                analyzedPageId,
                name,
                domain,
                path,
                expiresAt,
                maxAgeSeconds,
                isSecure,
                isHttpOnly,
                sameSite,
                isSessionCookie,
                observedAt);
        }
    }
}

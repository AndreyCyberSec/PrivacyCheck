using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class ThirdPartyObservation
    {
        public Guid IdThirdPartyObservation { get; private set; }

        public Guid AnalyzedPageId { get; private set; }

        public string Domain { get; private set; } = string.Empty;

        public ThirdPartyType Type { get; private set; }

        public ThirdPartyObservationMethod Method { get; private set; }

        public DateTime ObservedAt { get; private set; }

        public AnalyzedPage AnalyzedPage { get; private set; } = null!;

        protected ThirdPartyObservation() { }

        private ThirdPartyObservation(
            Guid analyzedPageId,
            string domain,
            ThirdPartyType type,
            ThirdPartyObservationMethod method,
            DateTime observedAt)
        {
            IdThirdPartyObservation = Guid.NewGuid();
            AnalyzedPageId = analyzedPageId;
            Domain = domain;
            Type = type;
            Method = method;
            ObservedAt = observedAt;
        }

        public static ThirdPartyObservation Create(
            Guid analyzedPageId,
            string domain,
            ThirdPartyType type,
            ThirdPartyObservationMethod method,
            DateTime observedAt)
        {
            if (analyzedPageId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da página analisada é obrigatório.",
                    nameof(analyzedPageId));

            if (string.IsNullOrWhiteSpace(domain))
                throw new ArgumentException(
                    "O domínio externo é obrigatório.",
                    nameof(domain));

            domain = domain.Trim().TrimEnd('.').ToLowerInvariant();

            if (domain.Length > 253)
                throw new ArgumentException(
                    $"O domínio deve possuir no máximo 253 caracteres.",
                    nameof(domain));

            if (Uri.CheckHostName(domain) == UriHostNameType.Unknown)
                throw new ArgumentException(
                    "O domínio externo informado é inválido.",
                    nameof(domain));

            if (!Enum.IsDefined(typeof(ThirdPartyType), type))
                throw new ArgumentException(
                    "A categoria do serviço externo é inválida.",
                    nameof(type));

            if (!Enum.IsDefined(typeof(ThirdPartyObservationMethod), method))
                throw new ArgumentException(
                    "O método de identificação informado é inválido.",
                    nameof(method));

            if (observedAt == default)
                throw new ArgumentException(
                    "A data da observação é obrigatória.",
                    nameof(observedAt));

            return new ThirdPartyObservation(
                analyzedPageId,
                domain,
                type,
                method,
                observedAt);
        }
    }
}

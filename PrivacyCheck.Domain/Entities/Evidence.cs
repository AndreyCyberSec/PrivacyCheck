using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
     public class Evidence
    {
        public Guid IdEvidence { get; private set; }

        public Guid FindingId { get; private set; }

        public EvidenceType Type { get; private set; }

        public string? SourceUrl { get; private set; }

        public string Content { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public DateTime CollectedAt { get; private set; }

        public Finding Finding { get; private set; } = null!;

        // Construtor utilizado pelo Entity Framework
        protected Evidence()
        {
        }

        private Evidence(
            Guid findingId,
            EvidenceType type,
            string? sourceUrl,
            string content,
            string? description,
            DateTime collectedAt)
        {
            IdEvidence = Guid.NewGuid();
            FindingId = findingId;
            Type = type;
            SourceUrl = sourceUrl;
            Content = content;
            Description = description;
            CollectedAt = collectedAt;
        }

        public static Evidence Create(
            Guid findingId,
            EvidenceType type,
            string content,
            DateTime collectedAt,
            string? sourceUrl = null,
            string? description = null)
        {
            if (findingId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador do indicador é obrigatório.",
                    nameof(findingId));

            if (!Enum.IsDefined(typeof(EvidenceType), type))
                throw new ArgumentException(
                    "O tipo da evidência é inválido.",
                    nameof(type));

            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentException(
                    "O conteúdo da evidência é obrigatório.",
                    nameof(content));

            int maxContentLength = GetMaxContentLength(type);

            if (content.Length > maxContentLength)
                throw new ArgumentException(
                    $"O conteúdo deve possuir no máximo {maxContentLength} caracteres para este tipo de evidência.",
                    nameof(content));

            if (collectedAt == default)
                throw new ArgumentException(
                    "A data de coleta é obrigatória.",
                    nameof(collectedAt));

            if (sourceUrl != null)
            {
                sourceUrl = sourceUrl.Trim();

                if (string.IsNullOrWhiteSpace(sourceUrl))
                    throw new ArgumentException(
                        "A URL de origem não pode ser vazia.",
                        nameof(sourceUrl));

                if (sourceUrl.Length > 2048)
                    throw new ArgumentException(
                        $"A URL deve possuir no máximo 2048 caracteres.",
                        nameof(sourceUrl));

                if (!Uri.TryCreate(
                    sourceUrl,
                    UriKind.Absolute,
                    out Uri? uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp &&
                     uri.Scheme != Uri.UriSchemeHttps))
                {
                    throw new ArgumentException(
                        "A URL de origem deve utilizar HTTP ou HTTPS.",
                        nameof(sourceUrl));
                }
            }

            if (description != null)
            {
                description = description.Trim();

                if (string.IsNullOrWhiteSpace(description))
                    description = null;
                else if (description.Length > 500)
                    throw new ArgumentException(
                        $"A descrição deve possuir no máximo 500 caracteres.",
                        nameof(description));
            }

            return new Evidence(
                findingId,
                type,
                sourceUrl,
                content,
                description,
                collectedAt);
        }

        private static int GetMaxContentLength(EvidenceType type)
        {
            return type switch
            {
                EvidenceType.Text =>
                    4000,

                EvidenceType.Link =>
                    4000,

                EvidenceType.HtmlElement =>
                    10000,

                EvidenceType.Metadata =>
                    10000,

                EvidenceType.HttpHeader =>
                    10000,

                EvidenceType.Cookie =>
                    10000,

                EvidenceType.Script =>
                    10000,

                _ => throw new ArgumentException(
                    "Não existe um limite definido para este tipo de evidência.",
                    nameof(type))
            };
        }
    }
}

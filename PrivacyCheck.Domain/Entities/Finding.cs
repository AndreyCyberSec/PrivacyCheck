using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class Finding
    {
        public Guid IdFinding { get; private set; }

        public Guid AnalysisAttemptId { get; private set; }

        public Guid? AnalyzedPageId { get; private set; }

        public FindingCode Code { get; private set; }

        public FindingCategory Category { get; private set; }

        public string Title { get; private set; } = string.Empty;

        public string Description { get; private set; } = string.Empty;

        public FindingStatus Status { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public AnalysisAttempt AnalysisAttempt { get; private set; } = null!;

        public AnalyzedPage? AnalyzedPage { get; private set; }

        // Construtor utilizado pelo Entity Framework
        protected Finding()
        {
        }

        private Finding(
            Guid analysisAttemptId,
            Guid? analyzedPageId,
            FindingCode code,
            FindingCategory category,
            string title,
            string description,
            FindingStatus status,
            DateTime createdAt)
        {
            IdFinding = Guid.NewGuid();
            AnalysisAttemptId = analysisAttemptId;
            AnalyzedPageId = analyzedPageId;
            Code = code;
            Category = category;
            Title = title;
            Description = description;
            Status = status;
            CreatedAt = createdAt;
        }

        public static Finding Create(
            Guid analysisAttemptId,
            Guid? analyzedPageId,
            FindingCode code,
            string title,
            string description,
            FindingStatus status,
            DateTime createdAt)
        {
            if (analysisAttemptId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da tentativa de análise é obrigatório.",
                    nameof(analysisAttemptId));

            if (analyzedPageId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da página analisada é inválido.",
                    nameof(analyzedPageId));

            if (!Enum.IsDefined(typeof(FindingCode), code))
                throw new ArgumentException(
                    "O código do indicador é inválido.",
                    nameof(code));

            if (!Enum.IsDefined(typeof(FindingStatus), status))
                throw new ArgumentException(
                    "O status do indicador é inválido.",
                    nameof(status));

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException(
                    "O título do indicador é obrigatório.",
                    nameof(title));

            if (title.Trim().Length > 150)
                throw new ArgumentException(
                    $"O título deve possuir no máximo 150 caracteres.",
                    nameof(title));

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException(
                    "A descrição do indicador é obrigatória.",
                    nameof(description));

            if (description.Trim().Length > 2000)
                throw new ArgumentException(
                    $"A descrição deve possuir no máximo 2000 caracteres.",
                    nameof(description));

            if (createdAt == default)
                throw new ArgumentException(
                    "A data de criação é obrigatória.",
                    nameof(createdAt));

            FindingCategory category = GetCategoryFromCode(code);

            return new Finding(
                analysisAttemptId,
                analyzedPageId,
                code,
                category,
                title.Trim(),
                description.Trim(),
                status,
                createdAt);
        }

        private static FindingCategory GetCategoryFromCode(
            FindingCode code)
        {
            return code switch
            {
                FindingCode.PrivacyPolicyFound =>
                    FindingCategory.PrivacyPolicy,

                FindingCode.CookiePolicyFound =>
                    FindingCategory.CookiePolicy,

                FindingCode.DataCollectionIdentified =>
                    FindingCategory.DataCollection,

                FindingCode.DataPurposeIdentified =>
                    FindingCategory.DataPurpose,

                FindingCode.DataSharingIdentified =>
                    FindingCategory.DataSharing,

                FindingCode.DataDeletionInformationFound =>
                    FindingCategory.DataDeletion,

                FindingCode.UserRightsInformationFound =>
                    FindingCategory.UserRights,

                FindingCode.SecurityMechanismIdentified =>
                    FindingCategory.Security,

                FindingCode.ThirdPartyIdentified =>
                    FindingCategory.ThirdParty,

                _ => throw new ArgumentException(
                    "Não existe uma categoria associada ao código informado.",
                    nameof(code))
            };
        }
    }
}

using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Entities
{
    public class ReportArtifact
    {
        public Guid IdReportArtifact { get; private set; }

        public Guid AnalysisAttemptId { get; private set; }

        public ReportArtifactFormat Format { get; private set; }

        public ReportArtifactStatus Status { get; private set; }

        public string FileName { get; private set; } = string.Empty;

        public string? StorageKey { get; private set; }

        public long? FileSizeBytes { get; private set; }

        public string? Sha256Hash { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? StartedAt { get; private set; }

        public DateTime? GeneratedAt { get; private set; }

        public DateTime? FailedAt { get; private set; }

        public DateTime ExpiresAt { get; private set; }

        public string? FailureReason { get; private set; }

        public string? FailureMessage { get; private set; }

        public AnalysisAttempt AnalysisAttempt { get; private set; } = null!;

        protected ReportArtifact() { }

        private ReportArtifact(
            Guid analysisAttemptId,
            ReportArtifactFormat format,
            string fileName,
            DateTime createdAt,
            DateTime expiresAt)
        {
            IdReportArtifact = Guid.NewGuid();
            AnalysisAttemptId = analysisAttemptId;
            Format = format;
            Status = ReportArtifactStatus.Pending;
            FileName = fileName;
            CreatedAt = createdAt;
            ExpiresAt = expiresAt;
        }

        public static ReportArtifact Create(
            Guid analysisAttemptId,
            ReportArtifactFormat format,
            string fileName,
            DateTime createdAt,
            DateTime expiresAt)
        {
            if (analysisAttemptId == Guid.Empty)
                throw new ArgumentException(
                    "O identificador da tentativa de análise é obrigatório.",
                    nameof(analysisAttemptId));

            if (!Enum.IsDefined(typeof(ReportArtifactFormat), format))
                throw new ArgumentException(
                    "O formato do relatório é inválido.",
                    nameof(format));

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException(
                    "O nome do arquivo é obrigatório.",
                    nameof(fileName));

            fileName = fileName.Trim();

            if (fileName.Length > 255)
                throw new ArgumentException(
                    $"O nome do arquivo deve possuir no máximo 255 caracteres.",
                    nameof(fileName));

            if (fileName != Path.GetFileName(fileName) ||
                fileName.Contains('/') ||
                fileName.Contains('\\') ||
                fileName == "." ||
                fileName == "..")
                throw new ArgumentException(
                    "O nome do arquivo não pode conter caminhos ou diretórios.",
                    nameof(fileName));

            if (format == ReportArtifactFormat.Pdf &&
                !fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(
                    "O nome do arquivo deve possuir a extensão PDF.",
                    nameof(fileName));

            if (createdAt == default)
                throw new ArgumentException(
                    "A data de criação é obrigatória.",
                    nameof(createdAt));

            if (expiresAt == default || expiresAt <= createdAt)
                throw new ArgumentException(
                    "A data de expiração deve ser posterior à criação.",
                    nameof(expiresAt));

            return new ReportArtifact(
                analysisAttemptId,
                format,
                fileName,
                createdAt,
                expiresAt);
        }

        public void StartGeneration(DateTime startedAt)
        {
            if (Status != ReportArtifactStatus.Pending)
                throw new InvalidOperationException(
                    "Somente relatórios pendentes podem iniciar a geração.");

            if (startedAt == default || startedAt < CreatedAt)
                throw new ArgumentException(
                    "A data de início da geração é inválida.",
                    nameof(startedAt));

            if (startedAt >= ExpiresAt)
                throw new InvalidOperationException(
                    "Não é possível iniciar a geração após a expiração do relatório.");

            Status = ReportArtifactStatus.Generating;
            StartedAt = startedAt;
        }

        public void Complete(
            string storageKey,
            long fileSizeBytes,
            string sha256Hash,
            DateTime generatedAt)
        {
            if (Status != ReportArtifactStatus.Generating)
                throw new InvalidOperationException(
                    "Somente relatórios em geração podem ser concluídos.");

            if (string.IsNullOrWhiteSpace(storageKey))
                throw new ArgumentException(
                    "A chave de armazenamento é obrigatória.",
                    nameof(storageKey));

            storageKey = storageKey.Trim();

            if (storageKey.Length > 500)
                throw new ArgumentException(
                    $"A chave de armazenamento deve possuir no máximo 500 caracteres.",
                    nameof(storageKey));

            if (storageKey.StartsWith('/') ||
                storageKey.StartsWith('\\') ||
                storageKey.Contains('\\') ||
                storageKey.Contains(':') ||
                storageKey.Split('/').Any(segment =>
                    segment == "." || segment == ".."))
                throw new ArgumentException(
                    "A chave de armazenamento deve ser um caminho relativo seguro.",
                    nameof(storageKey));

            if (fileSizeBytes <= 0)
                throw new ArgumentException(
                    "O tamanho do arquivo deve ser maior que zero.",
                    nameof(fileSizeBytes));

            if (string.IsNullOrWhiteSpace(sha256Hash) ||
                !Regex.IsMatch(sha256Hash, @"\A[0-9a-fA-F]{64}\z"))
                throw new ArgumentException(
                    "O hash SHA-256 informado é inválido.",
                    nameof(sha256Hash));

            if (generatedAt == default ||
                generatedAt < StartedAt ||
                generatedAt >= ExpiresAt)
                throw new ArgumentException(
                    "A data de geração é inválida.",
                    nameof(generatedAt));

            StorageKey = storageKey;
            FileSizeBytes = fileSizeBytes;
            Sha256Hash = sha256Hash.ToLowerInvariant();
            GeneratedAt = generatedAt;

            Status = ReportArtifactStatus.Completed;
        }

        public void MarkAsFailed(
            string failureReason,
            string failureMessage,
            DateTime failedAt)
        {
            if (Status != ReportArtifactStatus.Pending &&
                Status != ReportArtifactStatus.Generating)
                throw new InvalidOperationException(
                    "Somente relatórios pendentes ou em geração podem ser marcados como falhos.");

            if (string.IsNullOrWhiteSpace(failureReason))
                throw new ArgumentException(
                    "O motivo técnico da falha é obrigatório.",
                    nameof(failureReason));

            failureReason = failureReason.Trim();

            if (failureReason.Length > 20000)
                throw new ArgumentException(
                    $"O motivo técnico deve possuir no máximo 20000 caracteres.",
                    nameof(failureReason));

            if (string.IsNullOrWhiteSpace(failureMessage))
                throw new ArgumentException(
                    "A mensagem simplificada da falha é obrigatória.",
                    nameof(failureMessage));

            failureMessage = failureMessage.Trim();

            if (failureMessage.Length > 500)
                throw new ArgumentException(
                    $"A mensagem deve possuir no máximo 500 caracteres.",
                    nameof(failureMessage));

            if (failedAt == default || failedAt < CreatedAt)
                throw new ArgumentException(
                    "A data da falha é inválida.",
                    nameof(failedAt));

            FailureReason = failureReason;
            FailureMessage = failureMessage;
            FailedAt = failedAt;

            Status = ReportArtifactStatus.Failed;
        }
    }
}


using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class ReportArtifactConfiguration
    : IEntityTypeConfiguration<ReportArtifact>
{
    public void Configure(EntityTypeBuilder<ReportArtifact> builder)
    {
        builder.ToTable("ReportArtifacts");

        // Chave primária
        builder.HasKey(r => r.IdReportArtifact);

        builder.Property(r => r.IdReportArtifact)
            .ValueGeneratedNever();

        // Chave estrangeira
        builder.Property(r => r.AnalysisAttemptId)
            .IsRequired();

        // Formato e status
        builder.Property(r => r.Format)
            .IsRequired();

        builder.Property(r => r.Status)
            .IsRequired();

        // Nome do arquivo
        builder.Property(r => r.FileName)
            .IsRequired()
            .HasMaxLength(255);

        // Chave de armazenamento
        // Opcional enquanto o relatório não for gerado
        builder.Property(r => r.StorageKey)
            .HasMaxLength(500);

        // Tamanho do arquivo
        // Opcional enquanto o relatório não for gerado
        builder.Property(r => r.FileSizeBytes);

        // Hash SHA-256
        // Opcional enquanto o relatório não for gerado
        builder.Property(r => r.Sha256Hash)
            .HasMaxLength(64)
            .IsUnicode(false);

        // Motivo técnico da falha
        builder.Property(r => r.FailureReason)
            .HasMaxLength(20000);

        // Mensagem simplificada da falha
        builder.Property(r => r.FailureMessage)
            .HasMaxLength(500);

        // Datas
        builder.Property(r => r.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(r => r.StartedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.GeneratedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.FailedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetime2");

        // Relacionamento AnalysisAttempt 1:N ReportArtifact
        builder.HasOne(r => r.AnalysisAttempt)
            .WithMany()
            .HasForeignKey(r => r.AnalysisAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Índices
        builder.HasIndex(r => r.AnalysisAttemptId);

        builder.HasIndex(r => r.ExpiresAt);

        builder.HasIndex(r => r.StorageKey)
            .IsUnique();
    }
}

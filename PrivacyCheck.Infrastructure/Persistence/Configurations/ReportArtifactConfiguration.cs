
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class ReportArtifactConfiguration
    : IEntityTypeConfiguration<ReportArtifact>
{
    public void Configure(EntityTypeBuilder<ReportArtifact> builder)
    {
        // Nome da tabela
        builder.ToTable("ReportArtifacts");

        // Chave primária
        builder.HasKey(r => r.IdReportArtifact);

        builder.Property(r => r.IdReportArtifact)
            .ValueGeneratedNever();

        // Chave estrangeira da tentativa
        builder.Property(r => r.AnalysisAttemptId)
            .IsRequired();

        // Nome do arquivo
        builder.Property(r => r.FileName)
            .IsRequired()
            .HasMaxLength(255);

        // Chave de armazenamento
        builder.Property(r => r.StorageKey)
            .IsRequired()
            .HasMaxLength(500);

        // Tipo do arquivo
        builder.Property(r => r.Format)
            .IsRequired()
            .HasMaxLength(100);

        // Tamanho do arquivo em bytes
        builder.Property(r => r.FileSizeBytes)
            .IsRequired();

        // Hash SHA-256
        builder.Property(r => r.Sha256Hash)
            .IsRequired()
            .HasMaxLength(64)
            .IsUnicode(false);

        // Data de criação
        builder.Property(r => r.CreatedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        // Data de expiração
        builder.Property(r => r.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        // Relacionamento AnalysisAttempt 1:N ReportArtifact
        builder.HasOne(r => r.AnalysisAttempt)
            .WithMany()
            .HasForeignKey(r => r.AnalysisAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Índice para consultar relatórios por tentativa
        builder.HasIndex(r => r.AnalysisAttemptId);

        // Índice para localizar arquivos próximos da expiração
        builder.HasIndex(r => r.ExpiresAt);

        // Índice para localizar um arquivo pela chave de armazenamento
        builder.HasIndex(r => r.StorageKey)
            .IsUnique();
    }
}

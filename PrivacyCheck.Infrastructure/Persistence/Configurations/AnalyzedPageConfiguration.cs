
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class AnalyzedPageConfiguration
    : IEntityTypeConfiguration<AnalyzedPage>
{
    public void Configure(EntityTypeBuilder<AnalyzedPage> builder)
    {
        // Nome da tabela
        builder.ToTable("AnalyzedPages");

        // Chave primária
        builder.HasKey(p => p.IdAnalyzedPage);

        builder.Property(p => p.IdAnalyzedPage)
            .ValueGeneratedNever();

        // Chave estrangeira
        builder.Property(p => p.AnalysisAttemptId)
            .IsRequired();

        // URL original
        builder.Property(p => p.Url)
            .IsRequired()
            .HasMaxLength(2048);

        // URL normalizada
        builder.Property(p => p.NormalizedUrl)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(p => p.NormalizedUrlHash)
    .IsRequired()
    .HasMaxLength(64)
    .IsUnicode(false)
    .IsFixedLength();

        // Código HTTP
        builder.Property(p => p.HttpStatusCode);

        // Tipo de conteúdo
        builder.Property(p => p.ContentType)
            .HasMaxLength(200);

        // Profundidade do crawler
        builder.Property(p => p.Depth)
            .IsRequired();

        // Status do processamento
        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Datas
        builder.Property(p => p.DiscoveredAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        builder.Property(p => p.StartedAt)
            .HasColumnType("datetimeoffset");

        builder.Property(p => p.AnalyzedAt)
            .HasColumnType("datetimeoffset");

        // Motivo da falha
        builder.Property(p => p.FailureReason)
            .HasMaxLength(2000);

        // Relacionamento AnalysisAttempt 1:N AnalyzedPage
        builder.HasOne(p => p.AnalysisAttempt)
            .WithMany()
            .HasForeignKey(p => p.AnalysisAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Impede URLs normalizadas duplicadas na mesma tentativa
        builder.HasIndex(p => new
        {
            p.AnalysisAttemptId,
            p.NormalizedUrlHash
        }).IsUnique();
    }
}


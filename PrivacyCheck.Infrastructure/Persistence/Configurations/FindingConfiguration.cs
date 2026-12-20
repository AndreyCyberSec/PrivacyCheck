
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class FindingConfiguration
    : IEntityTypeConfiguration<Finding>
{
    public void Configure(EntityTypeBuilder<Finding> builder)
    {
        // Nome da tabela
        builder.ToTable("Findings");

        // Chave primária
        builder.HasKey(f => f.IdFinding);

        builder.Property(f => f.IdFinding)
            .ValueGeneratedNever();

        // Chave estrangeira da tentativa
        builder.Property(f => f.AnalysisAttemptId)
            .IsRequired();

        // Página associada (opcional)
        builder.Property(f => f.AnalyzedPageId)
            .IsRequired(false);

        // Código do resultado
        builder.Property(f => f.Code)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        // Categoria
        builder.Property(f => f.Category)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        // Título
        builder.Property(f => f.Title)
            .IsRequired()
            .HasMaxLength(150);

        // Descrição
        builder.Property(f => f.Description)
            .IsRequired()
            .HasMaxLength(2000);

        // Status
        builder.Property(f => f.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        // Data de criação
        builder.Property(f => f.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        // Relacionamento AnalysisAttempt 1:N Finding
        builder.HasOne(f => f.AnalysisAttempt)
            .WithMany()
            .HasForeignKey(f => f.AnalysisAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relacionamento AnalyzedPage 1:N Finding (opcional)
        builder.HasOne(f => f.AnalyzedPage)
            .WithMany()
            .HasForeignKey(f => f.AnalyzedPageId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unicidade dos resultados associados a uma página
        builder.HasIndex(f => new
        {
            f.AnalysisAttemptId,
            f.Code,
            f.AnalyzedPageId
        })
        .IsUnique()
        .HasFilter("[AnalyzedPageId] IS NOT NULL");

        // Unicidade dos resultados gerais da tentativa
        builder.HasIndex(f => new
        {
            f.AnalysisAttemptId,
            f.Code
        })
        .IsUnique()
        .HasFilter("[AnalyzedPageId] IS NULL");
    }
}


using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class EvidenceConfiguration
    : IEntityTypeConfiguration<Evidence>
{
    public void Configure(EntityTypeBuilder<Evidence> builder)
    {
        // Nome da tabela
        builder.ToTable("Evidences");

        // Chave primária
        builder.HasKey(e => e.IdEvidence);

        builder.Property(e => e.IdEvidence)
            .ValueGeneratedNever();

        // Chave estrangeira do Finding
        builder.Property(e => e.FindingId)
            .IsRequired();

        // Tipo da evidência
        builder.Property(e => e.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        // Conteúdo da evidência
        builder.Property(e => e.Content)
            .IsRequired()
            .HasMaxLength(10000);

        // URL de origem
        builder.Property(e => e.SourceUrl)
            .HasMaxLength(2048);

        // Descrição complementar
        builder.Property(e => e.Description)
            .HasMaxLength(500);

        // Data de criação
        builder.Property(e => e.CollectedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        // Relacionamento Finding 1:N Evidence
        builder.HasOne(e => e.Finding)
            .WithMany()
            .HasForeignKey(e => e.FindingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Índice para consultar evidências por Finding
        builder.HasIndex(e => e.FindingId);
    }
}

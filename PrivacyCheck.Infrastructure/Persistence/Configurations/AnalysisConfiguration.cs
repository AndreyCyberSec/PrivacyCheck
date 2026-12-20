
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class AnalysisConfiguration : IEntityTypeConfiguration<Analysis>
{
    public void Configure(EntityTypeBuilder<Analysis> builder)
    {
        // Nome da tabela
        builder.ToTable("Analyses");

        // Chave primária
        builder.HasKey(a => a.IdAnalysis);

        // Identificador
        builder.Property(a => a.IdAnalysis)
            .ValueGeneratedNever();

        // URL original
        builder.Property(a => a.TargetUrl)
            .IsRequired()
            .HasMaxLength(2048);

        // Domínio normalizado
        builder.Property(a => a.NormalizedDomain)
            .IsRequired()
            .HasMaxLength(253);

        // Hash do código de consulta
        builder.Property(a => a.AccessCodeHash)
            .IsRequired()
            .HasMaxLength(255);

        // Status da análise
        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Número da tentativa atual
        builder.Property(a => a.AttemptNumber)
            .IsRequired();

        // Datas
        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.StartedAt)
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.CompletedAt)
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.ExpiresAt)
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.CancellationRequestedAt)
            .HasColumnType("datetimeoffset");

        // Índices
        builder.HasIndex(a => a.NormalizedDomain);

        builder.HasIndex(a => a.ExpiresAt);
    }
}


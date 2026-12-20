
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class AnalysisAttemptConfiguration
    : IEntityTypeConfiguration<AnalysisAttempt>
{
    public void Configure(EntityTypeBuilder<AnalysisAttempt> builder)
    {
        // Nome da tabela
        builder.ToTable("AnalysisAttempts");

        // Chave primária
        builder.HasKey(a => a.IdAnalysisAttempt);

        builder.Property(a => a.IdAnalysisAttempt)
            .ValueGeneratedNever();

        // Chave estrangeira
        builder.Property(a => a.AnalysisId)
            .IsRequired();

        // Número da tentativa
        builder.Property(a => a.AttemptNumber)
            .IsRequired();

        // Status
        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Datas
        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.StartedAt)
            .HasColumnType("datetimeoffset");

        builder.Property(a => a.CompletedAt)
            .HasColumnType("datetimeoffset");

        // Motivo técnico da falha
        builder.Property(a => a.FailureReason)
            .HasMaxLength(2000);

        // Mensagem simplificada para o usuário
        builder.Property(a => a.FailureMessage)
            .HasMaxLength(500);

        // Relacionamento Analysis 1:N AnalysisAttempt
        builder.HasOne(a => a.Analysis)
            .WithMany()
            .HasForeignKey(a => a.AnalysisId)
            .OnDelete(DeleteBehavior.Cascade);

        // Impede tentativas duplicadas dentro da mesma análise
        builder.HasIndex(a => new
        {
            a.AnalysisId,
            a.AttemptNumber
        })
        .IsUnique();
    }
}


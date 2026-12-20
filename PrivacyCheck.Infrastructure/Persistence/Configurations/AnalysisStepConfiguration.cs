
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class AnalysisStepConfiguration
    : IEntityTypeConfiguration<AnalysisStep>
{
    public void Configure(EntityTypeBuilder<AnalysisStep> builder)
    {
        // Nome da tabela
        builder.ToTable("AnalysisSteps");

        // Chave primária
        builder.HasKey(s => s.IdAnalysisStep);

        builder.Property(s => s.IdAnalysisStep)
            .ValueGeneratedNever();

        // Chave estrangeira
        builder.Property(s => s.AnalysisAttemptId)
            .IsRequired();

        // Nome da etapa
        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        // Descrição
        builder.Property(s => s.Description)
            .IsRequired()
            .HasMaxLength(500);

        // Ordem de execução
        builder.Property(s => s.Order)
            .IsRequired();

        // Status
        builder.Property(s => s.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Datas
        builder.Property(s => s.StartedAt)
            .HasColumnType("datetimeoffset");

        builder.Property(s => s.CompletedAt)
            .HasColumnType("datetimeoffset");

        // Motivo da falha
        builder.Property(s => s.FailureReason)
            .HasMaxLength(2000);

        // Relacionamento AnalysisAttempt 1:N AnalysisStep
        builder.HasOne(s => s.AnalysisAttempt)
            .WithMany()
            .HasForeignKey(s => s.AnalysisAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Impede ordens duplicadas na mesma tentativa
        builder.HasIndex(s => new
        {
            s.AnalysisAttemptId,
            s.Order
        })
        .IsUnique();
    }
}



using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class ThirdPartyObservationConfiguration
    : IEntityTypeConfiguration<ThirdPartyObservation>
{
    public void Configure(EntityTypeBuilder<ThirdPartyObservation> builder)
    {
        // Nome da tabela
        builder.ToTable("ThirdPartyObservations");

        // Chave primária
        builder.HasKey(t => t.IdThirdPartyObservation);

        builder.Property(t => t.IdThirdPartyObservation)
            .ValueGeneratedNever();

        // Chave estrangeira da página analisada
        builder.Property(t => t.AnalyzedPageId)
            .IsRequired();

        // Domínio do serviço externo
        builder.Property(t => t.Domain)
            .IsRequired()
            .HasMaxLength(253);

        // Tipo do serviço externo
        builder.Property(t => t.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        // Método de identificação
        builder.Property(t => t.Method)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        // Data da observação
        builder.Property(t => t.ObservedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        // Relacionamento AnalyzedPage 1:N ThirdPartyObservation
        builder.HasOne(t => t.AnalyzedPage)
            .WithMany()
            .HasForeignKey(t => t.AnalyzedPageId)
            .OnDelete(DeleteBehavior.Cascade);

        // Índice para consultas por página
        builder.HasIndex(t => t.AnalyzedPageId);

        // Índice para consultas por domínio
        builder.HasIndex(t => t.Domain);
    }
}

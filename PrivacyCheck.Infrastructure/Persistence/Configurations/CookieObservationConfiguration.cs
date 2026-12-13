
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrivacyCheck.Domain.Entities;

namespace PrivacyCheck.Infrastructure.Persistence.Configurations;

public class CookieObservationConfiguration
    : IEntityTypeConfiguration<CookieObservation>
{
    public void Configure(EntityTypeBuilder<CookieObservation> builder)
    {
        // Nome da tabela
        builder.ToTable("CookieObservations");

        // Chave primária
        builder.HasKey(c => c.IdCookieObservation);

        builder.Property(c => c.IdCookieObservation)
            .ValueGeneratedNever();

        // Chave estrangeira da página analisada
        builder.Property(c => c.AnalyzedPageId)
            .IsRequired();

        // Nome do cookie
        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(256);

        // Domínio
        builder.Property(c => c.Domain)
            .HasMaxLength(253);

        // Caminho
        builder.Property(c => c.Path)
            .HasMaxLength(2048);

        // Cookie HTTP Only
        builder.Property(c => c.IsHttpOnly)
            .IsRequired();

        // Cookie Secure
        builder.Property(c => c.IsSecure)
            .IsRequired();

        // Política SameSite
        builder.Property(c => c.SameSite)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Data de expiração
        builder.Property(c => c.ExpiresAt)
            .HasColumnType("datetimeoffset");

        // Duração máxima em segundos
        builder.Property(c => c.MaxAgeSeconds);

        // Data de observação
        builder.Property(c => c.ObservedAt)
            .IsRequired()
            .HasColumnType("datetimeoffset");

        // Relacionamento AnalyzedPage 1:N CookieObservation
        builder.HasOne(c => c.AnalyzedPage)
            .WithMany()
            .HasForeignKey(c => c.AnalyzedPageId)
            .OnDelete(DeleteBehavior.Cascade);

        // Índice para consultas por página
        builder.HasIndex(c => c.AnalyzedPageId);

        // Índice para consultas por nome
        builder.HasIndex(c => c.Name);
    }
}

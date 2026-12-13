using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PrivacyCheck.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Infrastructure.Persistence.Context
{
    public class PrivacyCheckDbContext : DbContext
    {
        public PrivacyCheckDbContext(DbContextOptions<PrivacyCheckDbContext> options) : base(options)
        {
        }

        public DbSet<Analysis> Analyses => Set<Analysis>();

        public DbSet<AnalysisAttempt> AnalysisAttempts => Set<AnalysisAttempt>();

        public DbSet<AnalyzedPage> AnalyzedPages => Set<AnalyzedPage>();

        public DbSet<AnalysisStep> AnalysisSteps => Set<AnalysisStep>();

        public DbSet<Finding> Findings => Set<Finding>();

        public DbSet<Evidence> Evidences => Set<Evidence>();

        public DbSet<CookieObservation> CookieObservations => Set<CookieObservation>();

        public DbSet<ThirdPartyObservation> ThirdPartyObservations => Set<ThirdPartyObservation>();

        public DbSet<ReportArtifact> ReportArtifacts => Set<ReportArtifact>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(PrivacyCheckDbContext).Assembly);
        }
    }
}

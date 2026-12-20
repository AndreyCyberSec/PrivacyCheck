using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrivacyCheck.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Analyses",
                columns: table => new
                {
                    IdAnalysis = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    NormalizedDomain = table.Column<string>(type: "nvarchar(253)", maxLength: 253, nullable: false),
                    AccessCodeHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancellationRequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Analyses", x => x.IdAnalysis);
                });

            migrationBuilder.CreateTable(
                name: "AnalysisAttempts",
                columns: table => new
                {
                    IdAnalysisAttempt = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalysisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FailureMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisAttempts", x => x.IdAnalysisAttempt);
                    table.ForeignKey(
                        name: "FK_AnalysisAttempts_Analyses_AnalysisId",
                        column: x => x.AnalysisId,
                        principalTable: "Analyses",
                        principalColumn: "IdAnalysis",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnalysisSteps",
                columns: table => new
                {
                    IdAnalysisStep = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalysisAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisSteps", x => x.IdAnalysisStep);
                    table.ForeignKey(
                        name: "FK_AnalysisSteps_AnalysisAttempts_AnalysisAttemptId",
                        column: x => x.AnalysisAttemptId,
                        principalTable: "AnalysisAttempts",
                        principalColumn: "IdAnalysisAttempt",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnalyzedPages",
                columns: table => new
                {
                    IdAnalyzedPage = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalysisAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    NormalizedUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    NormalizedUrlHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    HttpStatusCode = table.Column<int>(type: "int", nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Depth = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DiscoveredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AnalyzedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalyzedPages", x => x.IdAnalyzedPage);
                    table.ForeignKey(
                        name: "FK_AnalyzedPages_AnalysisAttempts_AnalysisAttemptId",
                        column: x => x.AnalysisAttemptId,
                        principalTable: "AnalysisAttempts",
                        principalColumn: "IdAnalysisAttempt",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReportArtifacts",
                columns: table => new
                {
                    IdReportArtifact = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalysisAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Format = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    Sha256Hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GeneratedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: true),
                    FailureMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportArtifacts", x => x.IdReportArtifact);
                    table.ForeignKey(
                        name: "FK_ReportArtifacts_AnalysisAttempts_AnalysisAttemptId",
                        column: x => x.AnalysisAttemptId,
                        principalTable: "AnalysisAttempts",
                        principalColumn: "IdAnalysisAttempt",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CookieObservations",
                columns: table => new
                {
                    IdCookieObservation = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalyzedPageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(253)", maxLength: 253, nullable: true),
                    Path = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaxAgeSeconds = table.Column<long>(type: "bigint", nullable: true),
                    IsSecure = table.Column<bool>(type: "bit", nullable: false),
                    IsHttpOnly = table.Column<bool>(type: "bit", nullable: false),
                    SameSite = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsSessionCookie = table.Column<bool>(type: "bit", nullable: false),
                    ObservedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookieObservations", x => x.IdCookieObservation);
                    table.ForeignKey(
                        name: "FK_CookieObservations_AnalyzedPages_AnalyzedPageId",
                        column: x => x.AnalyzedPageId,
                        principalTable: "AnalyzedPages",
                        principalColumn: "IdAnalyzedPage",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Findings",
                columns: table => new
                {
                    IdFinding = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalysisAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalyzedPageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Findings", x => x.IdFinding);
                    table.ForeignKey(
                        name: "FK_Findings_AnalysisAttempts_AnalysisAttemptId",
                        column: x => x.AnalysisAttemptId,
                        principalTable: "AnalysisAttempts",
                        principalColumn: "IdAnalysisAttempt",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Findings_AnalyzedPages_AnalyzedPageId",
                        column: x => x.AnalyzedPageId,
                        principalTable: "AnalyzedPages",
                        principalColumn: "IdAnalyzedPage",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThirdPartyObservations",
                columns: table => new
                {
                    IdThirdPartyObservation = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalyzedPageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(253)", maxLength: 253, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ObservedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThirdPartyObservations", x => x.IdThirdPartyObservation);
                    table.ForeignKey(
                        name: "FK_ThirdPartyObservations_AnalyzedPages_AnalyzedPageId",
                        column: x => x.AnalyzedPageId,
                        principalTable: "AnalyzedPages",
                        principalColumn: "IdAnalyzedPage",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Evidences",
                columns: table => new
                {
                    IdEvidence = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FindingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CollectedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evidences", x => x.IdEvidence);
                    table.ForeignKey(
                        name: "FK_Evidences_Findings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "Findings",
                        principalColumn: "IdFinding",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Analyses_ExpiresAt",
                table: "Analyses",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_Analyses_NormalizedDomain",
                table: "Analyses",
                column: "NormalizedDomain");

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisAttempts_AnalysisId_AttemptNumber",
                table: "AnalysisAttempts",
                columns: new[] { "AnalysisId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisSteps_AnalysisAttemptId_Order",
                table: "AnalysisSteps",
                columns: new[] { "AnalysisAttemptId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnalyzedPages_AnalysisAttemptId_NormalizedUrlHash",
                table: "AnalyzedPages",
                columns: new[] { "AnalysisAttemptId", "NormalizedUrlHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CookieObservations_AnalyzedPageId",
                table: "CookieObservations",
                column: "AnalyzedPageId");

            migrationBuilder.CreateIndex(
                name: "IX_CookieObservations_Name",
                table: "CookieObservations",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Evidences_FindingId",
                table: "Evidences",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_Findings_AnalysisAttemptId_Code",
                table: "Findings",
                columns: new[] { "AnalysisAttemptId", "Code" },
                unique: true,
                filter: "[AnalyzedPageId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Findings_AnalysisAttemptId_Code_AnalyzedPageId",
                table: "Findings",
                columns: new[] { "AnalysisAttemptId", "Code", "AnalyzedPageId" },
                unique: true,
                filter: "[AnalyzedPageId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Findings_AnalyzedPageId",
                table: "Findings",
                column: "AnalyzedPageId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportArtifacts_AnalysisAttemptId",
                table: "ReportArtifacts",
                column: "AnalysisAttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportArtifacts_ExpiresAt",
                table: "ReportArtifacts",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReportArtifacts_StorageKey",
                table: "ReportArtifacts",
                column: "StorageKey",
                unique: true,
                filter: "[StorageKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyObservations_AnalyzedPageId",
                table: "ThirdPartyObservations",
                column: "AnalyzedPageId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdPartyObservations_Domain",
                table: "ThirdPartyObservations",
                column: "Domain");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalysisSteps");

            migrationBuilder.DropTable(
                name: "CookieObservations");

            migrationBuilder.DropTable(
                name: "Evidences");

            migrationBuilder.DropTable(
                name: "ReportArtifacts");

            migrationBuilder.DropTable(
                name: "ThirdPartyObservations");

            migrationBuilder.DropTable(
                name: "Findings");

            migrationBuilder.DropTable(
                name: "AnalyzedPages");

            migrationBuilder.DropTable(
                name: "AnalysisAttempts");

            migrationBuilder.DropTable(
                name: "Analyses");
        }
    }
}

using PrivacyCheck.Application.DTOs;
using PrivacyCheck.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PrivacyCheck.Infrastructure.Reports;

public class QuestPdfReportGenerator : IReportPdfGenerator
{
    public byte[] Generate(AnalysisReportResponse report)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(30);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10));
                page.Header().Column(col =>
                {
                    col.Item().Text("PrivacyCheck - Relatorio de Analise").FontSize(18).SemiBold().FontColor("#7A2E45");
                    col.Item().Text("Documento informativo. Nao constitui auditoria juridica ou certificacao LGPD.").FontSize(9).FontColor("#666666");
                });
                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Text($"Dominio: {report.NormalizedDomain}").SemiBold();
                    col.Item().Text($"URL: {report.TargetUrl}");
                    col.Item().Text($"Status: {report.Status} | Criada em: {report.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm} | Concluida: {(report.CompletedAt?.ToLocalTime().ToString("dd/MM/yyyy HH:mm") ?? "-")}");
                    col.Item().LineHorizontal(1).LineColor("#EADFE2");

                    col.Item().Text("Indicadores").FontSize(13).SemiBold();
                    if (report.Findings.Count == 0) col.Item().Text("Nenhum indicador registrado.");
                    foreach (var f in report.Findings)
                    {
                        col.Item().Border(1).BorderColor("#EADFE2").Padding(8).Column(c =>
                        {
                            c.Item().Text($"{f.Title} [{f.Status}]").SemiBold();
                            c.Item().Text(f.Description);
                            foreach (var ev in f.Evidences.Take(2))
                                c.Item().Text($"Evidencia: {ev.Content}").FontSize(9).FontColor("#555555");
                        });
                    }

                    col.Item().Text("Cookies observados").FontSize(13).SemiBold();
                    col.Item().Text(report.Cookies.Count == 0 ? "Nenhum cookie observado." : string.Join("\n", report.Cookies.Take(30).Select(c => $"- {c.Name} ({c.Domain ?? "-"}) secure={c.IsSecure} httpOnly={c.IsHttpOnly} sameSite={c.SameSite}")));

                    col.Item().Text("Dominios de terceiros").FontSize(13).SemiBold();
                    col.Item().Text(report.ThirdParties.Count == 0 ? "Nenhum dominio de terceiro observado." : string.Join("\n", report.ThirdParties.Take(30).Select(t => $"- {t.Domain} | {t.Type} | {t.Method}")));

                    col.Item().Text("Paginas analisadas").FontSize(13).SemiBold();
                    col.Item().Text(report.Pages.Count == 0 ? "Nenhuma pagina registrada." : string.Join("\n", report.Pages.Select(p => $"- [{p.Status}] {p.Url} ({p.HttpStatusCode?.ToString() ?? "sem status"})")));
                });
                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Gerado em ").FontSize(8).FontColor("#666666");
                    x.Span(DateTimeOffset.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(8).FontColor("#666666");
                });
            });
        });

        return doc.GeneratePdf();
    }
}

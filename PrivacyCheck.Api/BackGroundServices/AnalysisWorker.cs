using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PrivacyCheck.Api.Hubs;
using PrivacyCheck.Application.Interfaces;
using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;

namespace PrivacyCheck.Api.BackGroundServices;

public class AnalysisWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AnalysisWorker> _logger;

    public AnalysisWorker(IServiceScopeFactory scopeFactory, ILogger<AnalysisWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessNextAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex) { _logger.LogError(ex, "Erro no worker de analise."); }

            try { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        }
    }

    private async Task ProcessNextAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IAnalysisRepository>();
        var scanner = scope.ServiceProvider.GetRequiredService<IPageScanner>();
        var crawler = scope.ServiceProvider.GetRequiredService<ICrawlerService>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<AnalysisHub>>();

        var attempt = await repo.GetOldestPendingAttemptAsync(ct);
        if (attempt is null) return;
        var analysis = await repo.GetByIdAsync(attempt.AnalysisId, ct);
        if (analysis is null) return;

        var steps = (await repo.GetStepsByAttemptIdsAsync([attempt.IdAnalysisAttempt], ct)).OrderBy(s => s.Order).ToList();
        var now = DateTimeOffset.UtcNow;
        if (await repo.HasCancellationRequestedAsync(analysis.IdAnalysis, ct))
        {
            attempt.MarkAsCancelled(now);
            foreach (var s in steps.Where(s => s.Status == AnalysisStepStatus.Pending)) s.MarkAsSkipped(now);
            if (analysis.Status is AnalysisStatus.Pending or AnalysisStatus.Running) analysis.MarkAsCancelled(now);
            await repo.SaveChangesAsync(ct);
            await NotifyAsync(hub, analysis.IdAnalysis, "Cancelada", ct);
            return;
        }

        if (analysis.Status == AnalysisStatus.Pending) analysis.Start(now);
        attempt.Start(now);
        await repo.SaveChangesAsync(ct);
        await NotifyAsync(hub, analysis.IdAnalysis, "Iniciada", ct);

        var scanned = new List<(AnalyzedPage page, ScannedPageResult result)>();
        try
        {
            await RunStepAsync(steps, "Validacao", ct, repo, async () =>
            {
                if (await repo.HasCancellationRequestedAsync(analysis.IdAnalysis, ct)) throw new OperationCanceledException();
                await Task.CompletedTask;
            }, hub, analysis.IdAnalysis);

            await RunStepAsync(steps, "Coleta", ct, repo, async () =>
            {
                if (await repo.HasCancellationRequestedAsync(analysis.IdAnalysis, ct)) throw new OperationCanceledException();
                var crawl = await crawler.DiscoverPagesAsync(analysis.TargetUrl, 20, 2, ct);
                var targets = crawl.Pages.Count > 0 ? crawl.Pages : new List<CrawlPage> { new(analysis.TargetUrl, analysis.TargetUrl, 0) };
                foreach (var target in targets.Take(20))
                {
                    if (await repo.HasCancellationRequestedAsync(analysis.IdAnalysis, ct)) throw new OperationCanceledException();
                    var p = AnalyzedPage.Create(attempt.IdAnalysisAttempt, target.Url, target.NormalizedUrl, target.Depth, DateTimeOffset.UtcNow);
                    p.Start(DateTimeOffset.UtcNow);
                    var result = await scanner.ScanAsync(target.NormalizedUrl, ct);
                    if (result.Error is null) p.Complete(result.HttpStatusCode ?? 0, result.ContentType, DateTimeOffset.UtcNow);
                    else p.MarkAsFailed(result.Error, DateTimeOffset.UtcNow);
                    await repo.AddAnalyzedPageAsync(p, ct);
                    await repo.SaveChangesAsync(ct);
                    scanned.Add((p, result));
                }
            }, hub, analysis.IdAnalysis);

            await RunStepAsync(steps, "Analise", ct, repo, async () =>
            {
                if (await repo.HasCancellationRequestedAsync(analysis.IdAnalysis, ct)) throw new OperationCanceledException();
                foreach (var item in scanned)
                    await PersistObservationsAsync(repo, attempt.IdAnalysisAttempt, item.page.IdAnalyzedPage, item.result, ct);
            }, hub, analysis.IdAnalysis);

            await RunStepAsync(steps, "Consolidacao", ct, repo, async () => { await Task.CompletedTask; }, hub, analysis.IdAnalysis);

            var doneAt = DateTimeOffset.UtcNow;
            attempt.Complete(doneAt);
            if (analysis.Status == AnalysisStatus.Running) analysis.Complete(doneAt);
            await repo.SaveChangesAsync(ct);
            await NotifyAsync(hub, analysis.IdAnalysis, "Concluida", ct);
        }
        catch (OperationCanceledException)
        {
            var cancelledAt = DateTimeOffset.UtcNow;
            foreach (var step in steps.Where(s => s.Status is AnalysisStepStatus.Running or AnalysisStepStatus.Pending))
            {
                if (step.Status == AnalysisStepStatus.Running) step.MarkAsFailed("Cancelamento solicitado pelo usuario.", cancelledAt);
                else step.MarkAsSkipped(cancelledAt);
            }
            if (attempt.Status is AnalysisStatus.Running or AnalysisStatus.Pending) attempt.MarkAsCancelled(cancelledAt);
            if (analysis.Status is AnalysisStatus.Running or AnalysisStatus.Pending) analysis.MarkAsCancelled(cancelledAt);
            await repo.SaveChangesAsync(ct);
            await NotifyAsync(hub, analysis.IdAnalysis, "Cancelada", ct);
        }
        catch (Exception ex)
        {
            var failAt = DateTimeOffset.UtcNow;
            foreach (var step in steps.Where(s => s.Status is AnalysisStepStatus.Running or AnalysisStepStatus.Pending))
            {
                if (step.Status == AnalysisStepStatus.Running) step.MarkAsFailed(ex.Message, failAt);
                else step.MarkAsSkipped(failAt);
            }
            if (attempt.Status == AnalysisStatus.Running) attempt.MarkAsFailed(ex.ToString(), "Falha ao processar a analise.", failAt);
            if (analysis.Status == AnalysisStatus.Running) analysis.MarkAsFailed(failAt);
            await repo.SaveChangesAsync(ct);
            _logger.LogWarning(ex, "Analise {AnalysisId} falhou.", analysis.IdAnalysis);
            await NotifyAsync(hub, analysis.IdAnalysis, "Falhou", ct);
        }
    }

    private static async Task RunStepAsync(IReadOnlyList<AnalysisStep> steps, string name, CancellationToken ct, IAnalysisRepository repo, Func<Task> action, IHubContext<AnalysisHub> hub, Guid analysisId)
    {
        var step = steps.First(s => s.Name == name);
        step.Start(DateTimeOffset.UtcNow);
        await repo.SaveChangesAsync(ct);
        await NotifyAsync(hub, analysisId, $"Etapa: {name}", ct);
        await action();
        step.Complete(DateTimeOffset.UtcNow);
        await repo.SaveChangesAsync(ct);
        await NotifyAsync(hub, analysisId, $"Etapa concluida: {name}", ct);
    }

    private static Task NotifyAsync(IHubContext<AnalysisHub> hub, Guid analysisId, string message, CancellationToken ct) =>
        hub.Clients.Group(analysisId.ToString()).SendAsync("AnalysisUpdated", new { analysisId, message, at = DateTimeOffset.UtcNow }, ct);

    private static async Task PersistObservationsAsync(IAnalysisRepository repo, Guid attemptId, Guid pageId, ScannedPageResult scan, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        foreach (var cookie in scan.Cookies)
        {
            var sameSite = Enum.TryParse<CookieSameSite>(cookie.SameSite, true, out var ss) ? ss : CookieSameSite.Unspecified;
            await repo.AddCookieObservationAsync(CookieObservation.Create(pageId, cookie.Name, now, cookie.Domain, cookie.Path, null, cookie.Secure, cookie.HttpOnly, sameSite, true, null), ct);
        }
        foreach (var tp in scan.ThirdParties)
        {
            var type = Enum.TryParse<ThirdPartyType>(tp.Type, true, out var tt) ? tt : ThirdPartyType.Unknown;
            var method = Enum.TryParse<ThirdPartyObservationMethod>(tp.Method, true, out var tm) ? tm : ThirdPartyObservationMethod.Script;
            await repo.AddThirdPartyObservationAsync(ThirdPartyObservation.Create(pageId, tp.Domain, type, method, now), ct);
        }

        await AddFindingAsync(repo, attemptId, pageId, FindingCode.PrivacyPolicyFound,
            scan.PrivacyPolicyLinks.Count > 0 ? FindingStatus.Identified : FindingStatus.NotIdentified,
            "Politica de privacidade",
            scan.PrivacyPolicyLinks.Count > 0 ? "Foram encontrados links com indicio de politica de privacidade." : "Nenhum link evidente de politica de privacidade foi encontrado nesta pagina.",
            scan.PrivacyPolicyLinks.FirstOrDefault(), now, ct);
        await AddFindingAsync(repo, attemptId, pageId, FindingCode.DataCollectionIdentified,
            scan.FormFields.Count > 0 ? FindingStatus.Identified : FindingStatus.NotIdentified,
            "Coleta de dados em formularios",
            scan.FormFields.Count > 0 ? $"Campos de formulario detectados: {string.Join(", ", scan.FormFields.Take(10))}." : "Nenhum campo de formulario foi detectado nesta pagina.",
            scan.FinalUrl, now, ct);
        await AddFindingAsync(repo, attemptId, pageId, FindingCode.ThirdPartyIdentified,
            scan.ThirdParties.Count > 0 ? FindingStatus.Identified : FindingStatus.NotIdentified,
            "Servicos de terceiros",
            scan.ThirdParties.Count > 0 ? $"Foram observados {scan.ThirdParties.Count} dominio(s) de terceiros." : "Nenhum dominio de terceiro foi observado nesta pagina.",
            scan.FinalUrl, now, ct);
        await AddFindingAsync(repo, attemptId, pageId, FindingCode.SecurityMechanismIdentified,
            scan.HasHttps ? FindingStatus.Identified : FindingStatus.NotIdentified,
            "Uso de HTTPS",
            scan.HasHttps ? "A pagina analisada utiliza HTTPS." : "A pagina analisada nao utiliza HTTPS.",
            scan.FinalUrl, now, ct);

        await repo.SaveChangesAsync(ct);
    }

    private static async Task AddFindingAsync(IAnalysisRepository repo, Guid attemptId, Guid pageId, FindingCode code, FindingStatus status, string title, string description, string? evidenceUrl, DateTime now, CancellationToken ct)
    {
        var finding = Finding.Create(attemptId, pageId, code, title, description, status, now);
        await repo.AddFindingAsync(finding, ct);
        if (!string.IsNullOrWhiteSpace(evidenceUrl))
            await repo.AddEvidenceAsync(Evidence.Create(finding.IdFinding, EvidenceType.Link, evidenceUrl, now, evidenceUrl, "URL observada durante a analise."), ct);
    }
}

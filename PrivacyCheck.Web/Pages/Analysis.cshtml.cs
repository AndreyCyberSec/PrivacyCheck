using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrivacyCheck.Web.Pages;

public class AnalysisModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    public AnalysisModel(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = string.Empty;
    [BindProperty(SupportsGet = true)] public bool Created { get; set; }
    [BindProperty(SupportsGet = true)] public int Fp { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int Cp { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int Tp { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int Pp { get; set; } = 1;
    public const int PageSize = 5;

    public bool JustCreated => Created;
    public string? Error { get; set; }
    public AnalysisResponse? Analysis { get; set; }
    public ReportResponse? Report { get; set; }
    public string ApiBaseUrl => _config["ApiBaseUrl"] ?? "https://localhost:7214";

    public Paged<FindingResponse> PagedFindings { get; private set; } = Paged<FindingResponse>.Empty();
    public Paged<CookieResponse> PagedCookies { get; private set; } = Paged<CookieResponse>.Empty();
    public Paged<ThirdPartyResponse> PagedThirdParties { get; private set; } = Paged<ThirdPartyResponse>.Empty();
    public Paged<PageResponse> PagedPages { get; private set; } = Paged<PageResponse>.Empty();

    public int IdentifiedCount => Report?.Findings.Count(f => f.Status == "Identified") ?? 0;
    public int PartialCount => Report?.Findings.Count(f => f.Status == "PartiallyIdentified") ?? 0;
    public int NotIdentifiedCount => Report?.Findings.Count(f => f.Status == "NotIdentified") ?? 0;
    public int NotVerifiableCount => Report?.Findings.Count(f => f.Status == "NotVerifiable") ?? 0;

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(Code)) { Error = "Codigo de acesso nao informado."; return Page(); }
        await LoadAsync(Code.Trim());
        if (Analysis is null && string.IsNullOrWhiteSpace(Error)) Error = "Analise nao encontrada para este codigo.";
        BuildPages();
        return Page();
    }

    public async Task<IActionResult> OnGetStatusAsync(Guid id)
    {
        var client = _httpClientFactory.CreateClient("Api");
        var analysis = await client.GetFromJsonAsync<AnalysisResponse>($"/api/analyses/{id}");
        return new JsonResult(analysis);
    }

    public IActionResult OnPostRefresh()
    {
        return RedirectToPage(new { code = Code });
    }

    public async Task<IActionResult> OnPostCancelAsync()
    {
        if (string.IsNullOrWhiteSpace(Code)) return RedirectToPage("/Lookup");
        var client = _httpClientFactory.CreateClient("Api");
        try
        {
            var resp = await client.PostAsync($"/api/analyses/by-code/{Uri.EscapeDataString(Code.Trim())}/cancel", null);
            if (!resp.IsSuccessStatusCode && resp.StatusCode != System.Net.HttpStatusCode.NotFound)
                Error = "Nao foi possivel cancelar a analise.";
        }
        catch { Error = "Nao foi possivel conectar na API."; }
        await LoadAsync(Code.Trim());
        BuildPages();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (string.IsNullOrWhiteSpace(Code)) return RedirectToPage("/Lookup");
        var client = _httpClientFactory.CreateClient("Api");
        try
        {
            var resp = await client.DeleteAsync($"/api/analyses/by-code/{Uri.EscapeDataString(Code.Trim())}");
            if (resp.IsSuccessStatusCode) return RedirectToPage("/Lookup");
            Error = resp.StatusCode == System.Net.HttpStatusCode.NotFound ? "Analise nao encontrada." : "Nao foi possivel excluir.";
        }
        catch { Error = "Nao foi possivel conectar na API."; }
        await LoadAsync(Code.Trim());
        BuildPages();
        return Page();
    }

    private void BuildPages()
    {
        PagedFindings = PageOf(Report?.Findings ?? [], Fp);
        PagedCookies = PageOf(Report?.Cookies ?? [], Cp);
        PagedThirdParties = PageOf(Report?.ThirdParties ?? [], Tp);
        PagedPages = PageOf(Report?.Pages ?? [], Pp);
    }

    private static Paged<T> PageOf<T>(IReadOnlyList<T> items, int page)
    {
        var totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)PageSize));
        var current = Math.Min(Math.Max(page, 1), totalPages);
        var slice = items.Skip((current - 1) * PageSize).Take(PageSize).ToList();
        return new Paged<T>(slice, current, totalPages, items.Count);
    }

    public string PageUrl(int? fp = null, int? cp = null, int? tp = null, int? pp = null)
    {
        return Url.Page("/Analysis", new { code = Code, fp = fp ?? Fp, cp = cp ?? Cp, tp = tp ?? Tp, pp = pp ?? Pp }) ?? "#";
    }

    public static string FriendlyFinding(string code) => code switch
    {
        "PrivacyPolicyFound" => "Verifica se existe um link para politica de privacidade.",
        "CookiePolicyFound" => "Verifica se existe politica especifica de cookies.",
        "DataCollectionIdentified" => "Verifica se ha formularios pedindo dados.",
        "DataPurposeIdentified" => "Verifica se o site informa para que usa os dados.",
        "DataSharingIdentified" => "Verifica se o site informa compartilhamento de dados.",
        "DataDeletionInformationFound" => "Verifica se informa como pedir exclusao dos dados.",
        "UserRightsInformationFound" => "Verifica se informa direitos do titular (LGPD).",
        "SecurityMechanismIdentified" => "Verifica sinais basicos de seguranca (HTTPS).",
        "ThirdPartyIdentified" => "Verifica servicos de terceiros carregados na pagina.",
        _ => "Indicador observado durante a analise."
    };

    public static string FriendlyStatus(string status) => status switch
    {
        "Identified" => "Encontramos um sinal",
        "PartiallyIdentified" => "Encontramos sinal parcial",
        "NotIdentified" => "Nao encontramos sinal",
        "NotVerifiable" => "Nao foi possivel confirmar",
        _ => status
    };

    public static string StatusHelp(string status) => status switch
    {
        "Identified" => "Achamos evidencia disso na pagina analisada.",
        "PartiallyIdentified" => "Achamos algum sinal, mas ele pode estar incompleto.",
        "NotIdentified" => "Nao achamos sinal nas paginas analisadas. Isso nao garante que nao exista em outro lugar.",
        "NotVerifiable" => "Nao deu para confirmar com a analise automatica.",
        _ => ""
    };

    private async Task LoadAsync(string code)
    {
        var client = _httpClientFactory.CreateClient("Api");
        try
        {
            var a = await client.GetAsync($"/api/analyses/by-code/{Uri.EscapeDataString(code)}");
            if (!a.IsSuccessStatusCode)
            {
                if (a.StatusCode == System.Net.HttpStatusCode.NotFound) { Error = "Analise nao encontrada para este codigo."; return; }
                Error = "Nao foi possivel consultar a analise."; return;
            }
            Analysis = await a.Content.ReadFromJsonAsync<AnalysisResponse>();
            var r = await client.GetAsync($"/api/reports/by-code/{Uri.EscapeDataString(code)}");
            if (r.IsSuccessStatusCode) Report = await r.Content.ReadFromJsonAsync<ReportResponse>();
        }
        catch { Error = "Nao foi possivel conectar na API. Verifique se a API esta em execucao."; }
    }

    public record Paged<T>(IReadOnlyList<T> Items, int Current, int TotalPages, int TotalItems)
    {
        public static Paged<T> Empty() => new([], 1, 1, 0);
        public bool HasPrev => Current > 1;
        public bool HasNext => Current < TotalPages;
        public int From => TotalItems == 0 ? 0 : ((Current - 1) * PageSize) + 1;
        public int To => Math.Min(Current * PageSize, TotalItems);
    }

    public record AnalysisStepResponse(string Name, string Description, int Order, string Status, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, string? FailureReason);
    public record AnalysisAttemptResponse(Guid AttemptId, int AttemptNumber, string Status, DateTimeOffset CreatedAt, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, string? FailureMessage, List<AnalysisStepResponse> Steps);
    public record AnalysisResponse(Guid AnalysisId, string TargetUrl, string NormalizedDomain, string Status, int AttemptNumber, DateTimeOffset CreatedAt, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? CancellationRequestedAt, List<AnalysisAttemptResponse> Attempts);
    public record EvidenceResponse(string Type, string? SourceUrl, string Content, string? Description, DateTime CollectedAt);
    public record FindingResponse(string Code, string Category, string Title, string Description, string Status, DateTime CreatedAt, List<EvidenceResponse> Evidences);
    public record CookieResponse(string Name, string? Domain, string? Path, bool IsSecure, bool IsHttpOnly, string SameSite, bool IsSessionCookie, DateTime ObservedAt);
    public record ThirdPartyResponse(string Domain, string Type, string Method, DateTime ObservedAt);
    public record PageResponse(string Url, string NormalizedUrl, int? HttpStatusCode, string? ContentType, int Depth, string Status, DateTimeOffset DiscoveredAt, DateTimeOffset? AnalyzedAt, string? FailureReason);
    public record ReportResponse(Guid AnalysisId, string TargetUrl, string NormalizedDomain, string Status, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, DateTimeOffset? ExpiresAt, List<PageResponse> Pages, List<FindingResponse> Findings, List<CookieResponse> Cookies, List<ThirdPartyResponse> ThirdParties);
}

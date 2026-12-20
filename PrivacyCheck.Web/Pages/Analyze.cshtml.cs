using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrivacyCheck.Web.Pages;

public class AnalyzeModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    public AnalyzeModel(IHttpClientFactory httpClientFactory) => _httpClientFactory = httpClientFactory;

    [BindProperty] public string TargetUrl { get; set; } = string.Empty;
    [BindProperty] public bool AcceptedTerms { get; set; }
    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!AcceptedTerms)
        {
            Error = "Voce precisa aceitar os termos para iniciar a analise.";
            return Page();
        }

        var client = _httpClientFactory.CreateClient("Api");
        try
        {
            var response = await client.PostAsJsonAsync("/api/analyses", new { targetUrl = TargetUrl });
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<CreateAnalysisResponse>();
                if (created is not null)
                    return RedirectToPage("/Analysis", new { code = created.AccessCode, created = 1 });
            }

            var err = await response.Content.ReadFromJsonAsync<ApiError>();
            Error = err?.Error ?? "Nao foi possivel criar a analise.";
        }
        catch
        {
            Error = "Nao foi possivel conectar na API. Verifique se a API esta em execucao.";
        }
        return Page();
    }

    public record CreateAnalysisResponse(Guid AnalysisId, string AccessCode, string Status, DateTimeOffset CreatedAt);
    public record ApiError(string Error);
}

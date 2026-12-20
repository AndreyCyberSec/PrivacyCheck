using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrivacyCheck.Web.Pages;

public class LookupModel : PageModel
{
    [BindProperty] public string AccessCode { get; set; } = string.Empty;
    public string? Error { get; set; }

    public void OnGet() { }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(AccessCode))
        {
            Error = "Informe o codigo de acesso.";
            return Page();
        }
        return RedirectToPage("/Analysis", new { code = AccessCode.Trim() });
    }
}

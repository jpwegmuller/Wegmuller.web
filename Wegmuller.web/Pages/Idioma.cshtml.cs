using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Wegmuller.Pages;

// PageModel muy sencillo que:
// 1) valida que el idioma esté en appsettings.json
// 2) guarda cookie de cultura durante 1 año
// 3) redirige a la página anterior (o a /Index si no hay referer)
public class IdiomaModel(IConfiguration cfg) : PageModel
{
    private readonly IConfiguration _cfg = cfg;

    [BindProperty(SupportsGet = true)]
    public string? Culture { get; set; }

    public IActionResult OnGet()
    {
        var supported = _cfg.GetSection("Localization:SupportedCultures")
                            .Get<string[]>() ?? Array.Empty<string>();

        if (!string.IsNullOrWhiteSpace(Culture) &&
            supported.Contains(Culture, StringComparer.OrdinalIgnoreCase))
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(Culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = false,
                    Secure = true,
                    SameSite = SameSiteMode.Lax
                }
            );
        }

        var referer = Request.Headers.Referer.ToString();
        return (!string.IsNullOrWhiteSpace(referer) && Url.IsLocalUrl(referer))
            ? LocalRedirect(referer)
            : RedirectToPage("/Index");
    }
}

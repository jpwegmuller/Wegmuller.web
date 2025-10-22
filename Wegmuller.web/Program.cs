// Program.cs (NET 10, C# 12) — Razor Pages con i18n (es,en,de,fr,it) y medidas base de seguridad/rendimiento

using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------
// 1) Servicios
// ---------------------------

// Localización: los .resx vivirán en /Resources
builder.Services.AddLocalization(opts => opts.ResourcesPath = "Resources");

// Razor Pages + antiforgery automático en acciones que modifican estado
builder.Services.AddRazorPages(opts =>
{
    opts.Conventions.ConfigureFilter(new AutoValidateAntiforgeryTokenAttribute());
});

// Compresión (gzip/brotli) también sobre HTTPS
builder.Services.AddResponseCompression(opts => { opts.EnableForHttps = true; });

// Antiforgery: cookie segura con prefijo __Host
builder.Services.AddAntiforgery(opts =>
{
    opts.Cookie.Name = "__Host-AntiXsrf";
    opts.Cookie.HttpOnly = true;
    opts.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opts.Cookie.SameSite = SameSiteMode.Strict;
});

// Idiomas soportados (fijos: es, en, de, fr, it)
var supportedCodes = new[] { "es", "en", "de", "fr", "it" };
var supportedCultures = supportedCodes.Select(c => new CultureInfo(c)).ToList();

var app = builder.Build();

// ---------------------------
// 2) Pipeline HTTP
// ---------------------------

// Errores y HSTS en producción
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Siempre HTTPS
app.UseHttpsRedirection();

// Archivos estáticos con caché agresiva (365 días).
// Usa "asp-append-version" en tus <link>/<script>/<img> para bustear caché al desplegar.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        const int days = 365;
        ctx.Context.Response.Headers.CacheControl = $"public,max-age={days * 24 * 60 * 60}";
    }
});

// Compresión de respuestas
app.UseResponseCompression();

// Localización: cookie de cultura + lista de culturas soportadas
app.UseRequestLocalization(new RequestLocalizationOptions
{
    // Por defecto "es" si está en la lista; si no, la primera
    DefaultRequestCulture = new RequestCulture(
        supportedCodes.Contains("es") ? "es" : supportedCodes.First()
    ),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
    // Nota: el proveedor de cookie ya está incluido por defecto.
    // Si quieres permitir querystring (?culture=xx), podrías añadir:
    // .AddInitialRequestCultureProvider(new QueryStringRequestCultureProvider())
});

// Cabeceras de seguridad básicas + CSP compatible con Bootstrap 5.3 desde jsDelivr.
// Si cambias de CDN, ajusta dominios aquí.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;

    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer-when-downgrade";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

    // CSP: ajusta si introduces otros CDNs o scripts inline con nonce.
    // style-src incluye 'unsafe-inline' para facilitar Bootstrap; más adelante podemos migrar a nonce.
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "img-src 'self' data: https:; " +
        "style-src 'self' https://cdn.jsdelivr.net https://cdn.jsdelivr.net/npm/bootstrap@ 'unsafe-inline'; " +
        "script-src 'self' https://cdn.jsdelivr.net https://cdn.jsdelivr.net/npm/bootstrap@; " +
        "font-src 'self' https://cdn.jsdelivr.net data:; " +
        "connect-src 'self'; " +
        "frame-ancestors 'none'; " +
        "upgrade-insecure-requests";

    await next();
});

app.UseRouting();

// Endpoints Razor Pages
app.MapRazorPages();

app.Run();


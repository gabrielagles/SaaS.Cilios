using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.HttpOverrides;
using SaaS.Cilios.Data;
using SaaS.Cilios.Services;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient();

builder.Services.AddScoped<AutenticacaoService>();
builder.Services.AddSingleton<EmailService>();

// Limite de tentativas por IP nas ações públicas de agendar/cancelar
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (contexto, token) =>
    {
        contexto.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await contexto.HttpContext.Response.WriteAsync(
            "Muitas tentativas em pouco tempo. Aguarde alguns minutos e tente de novo.", token);
    };
    options.AddPolicy("agendar", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));

    // Login do painel: bem mais restrito
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
    new MySqlServerVersion(new Version(5, 7, 32))));


builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

app.UseForwardedHeaders();

// Aplica migrations automaticamente ao iniciar (cria o banco se não existir)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var culturaApp = new CultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culturaApp),
    SupportedCultures = new List<CultureInfo> { culturaApp },
    SupportedUICultures = new List<CultureInfo> { culturaApp }
});

app.UseHttpsRedirection();

// Cabeçalhos de segurança em todas as respostas:
//  - nenhuma página pode ser exibida dentro de outro site (evita "clique disfarçado" no painel);
//  - o navegador não "adivinha" o tipo dos arquivos (fotos enviadas continuam sendo só imagens);
//  - links externos não recebem o endereço completo da página (ex.: o link secreto de cancelamento);
//  - a página não pede câmera, microfone nem localização.
app.Use(async (contexto, proximo) =>
{
    var h = contexto.Response.Headers;
    h["X-Frame-Options"] = "DENY";
    h["Content-Security-Policy"] = "frame-ancestors 'none'";
    h["X-Content-Type-Options"] = "nosniff";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    await proximo();
});

// Manifest do PWA gerado a partir da configuração (cada cliente tem o próprio nome).
app.MapGet("/manifest.json", (IConfiguration cfg, AppDbContext db) =>
{
    var nomePainel = db.ConfiguracoesConta.Select(c => c.NomePainel).FirstOrDefault();
    var nome = Marca.Nome(nomePainel, cfg);
    var manifest = new
    {
        name = nome,
        short_name = Marca.NomeCurto(nomePainel, cfg),
        description = "Agenda e controle financeiro",
        start_url = "/",
        scope = "/",
        display = "standalone",
        background_color = "#FFF8F7",
        theme_color = "#8E3B5B",
        icons = new[]
        {
            new { src = "/icons/icon-192.png", sizes = "192x192", type = "image/png" },
            new { src = "/icons/icon-512.png", sizes = "512x512", type = "image/png" }
        }
    };
    return Results.Json(manifest, contentType: "application/manifest+json");
});

app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

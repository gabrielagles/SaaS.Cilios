using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using SaaS.Cilios.Services;
using System.Net;
using System.Security.Claims;

namespace SaaS.Cilios.Controllers;

public class AccountController : Controller
{
    private readonly IConfiguration _config;
    private readonly ILogger<AccountController> _logger;
    private readonly AutenticacaoService _auth;
    private readonly EmailService _email;
    private readonly AppDbContext _context;

    public AccountController(
        IConfiguration config,
        ILogger<AccountController> logger,
        AutenticacaoService auth,
        EmailService email,
        AppDbContext context)
    {
        _config = config;
        _logger = logger;
        _auth = auth;
        _email = email;
        _context = context;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    // No máximo 5 tentativas a cada 10 minutos por IP (política "login", definida no Program.cs)
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string? usuario, string? senha)
    {
        var usuarioValido = _config["AppLogin:Usuario"] ?? "";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";

        // As duas conferências sempre acontecem (sem "atalho"), pra o tempo de resposta
        // não revelar se foi o usuário ou a senha que errou.
        var usuarioOk = SenhaHasher.IgualSeguro(usuario ?? "", usuarioValido);
        var senhaOk = await _auth.SenhaConfereAsync(senha ?? "");

        if (usuarioOk && senhaOk)
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Name, usuarioValido) };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });

            _logger.LogInformation("Login realizado, vindo de {Ip}", ip);
            return RedirectToAction("Index", "Home");
        }

        // Fica registrado no journalctl: dá pra ver se alguém está tentando entrar
        _logger.LogWarning("Falha de login vinda de {Ip}. Usuário informado: {Usuario}", ip, Limpar(usuario));

        await Task.Delay(800);   // desacelera quem tenta adivinhar a senha
        ViewBag.Erro = "Login ou senha incorretos.";
        return View();
    }

    // Só por POST com antiforgery: um link ou imagem em outro site não consegue deslogar a dona.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    // ---------- esqueci a senha ----------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult EsqueciSenha()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> EsqueciSenha(string? email)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
        var token = await _auth.CriarTokenRedefinicaoAsync(email ?? "");

        if (token != null)
        {
            var conta = await _context.ConfiguracoesConta.AsNoTracking().FirstOrDefaultAsync();
            var painel = Marca.Nome(conta?.NomePainel, _config);

            // O link usa o endereço configurado (App:UrlBase) e não o que veio na requisição,
            // pra ninguém conseguir forjar um link apontando para outro site.
            var baseUrl = (_config["App:UrlBase"] ?? $"{Request.Scheme}://{Request.Host}").TrimEnd('/');
            var link = baseUrl + Url.Action(nameof(RedefinirSenha), "Account", new { token });

            var texto = "Recebemos um pedido para criar uma nova senha do painel.\n\n" +
                        "Abra o link abaixo (vale por 30 minutos):\n" + link + "\n\n" +
                        "Se não foi você, ignore este e-mail. Nada será alterado.";
            var html = "<p>Recebemos um pedido para criar uma nova senha do painel.</p>" +
                       "<p><a href=\"" + WebUtility.HtmlEncode(link) + "\">Criar nova senha</a> (o link vale por 30 minutos)</p>" +
                       "<p>Se não foi você, ignore este e-mail. Nada será alterado.</p>";

            var erro = await _email.EnviarAsync((email ?? "").Trim(), "Nova senha do painel - " + painel, html, texto);
            if (erro != null)
            {
                _logger.LogError("Não foi possível enviar o e-mail de redefinição de senha: {Erro}", erro);
            }
            else
            {
                _logger.LogInformation("E-mail de redefinição de senha enviado (pedido vindo de {Ip})", ip);
            }
        }
        else
        {
            _logger.LogWarning("Pedido de redefinição de senha ignorado (e-mail diferente do cadastrado ou pedido recente), vindo de {Ip}", ip);
        }

        // Resposta sempre igual: não revela se o e-mail existe.
        ViewBag.Enviado = true;
        return View();
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> RedefinirSenha(string? token)
    {
        ViewBag.Token = token;
        ViewBag.TokenInvalido = !await _auth.TokenValidoAsync(token);
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> RedefinirSenha(string? token, string? novaSenha, string? repetir)
    {
        ViewBag.Token = token;

        if (!await _auth.TokenValidoAsync(token))
        {
            ViewBag.TokenInvalido = true;
            return View();
        }
        if (string.IsNullOrEmpty(novaSenha) || novaSenha.Length < 10)
        {
            ViewBag.Erro = "Use pelo menos 10 caracteres.";
            return View();
        }
        if (novaSenha != repetir)
        {
            ViewBag.Erro = "As senhas não conferem.";
            return View();
        }

        await _auth.RedefinirComTokenAsync(token, novaSenha);
        _logger.LogInformation("Senha do painel redefinida pelo link de e-mail");

        TempData["Sucesso"] = "Senha alterada. Entre com a nova senha.";
        return RedirectToAction(nameof(Login));
    }

    // Tira quebras de linha e limita o tamanho antes de gravar no log
    private static string Limpar(string? texto)
    {
        return new string((texto ?? "").Where(c => !char.IsControl(c)).Take(40).ToArray());
    }
}

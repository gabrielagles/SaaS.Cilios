using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using Microsoft.AspNetCore.RateLimiting;
using SaaS.Cilios.Models;
using SaaS.Cilios.Services;

namespace SaaS.Cilios.Controllers;

[Authorize]
public class ContaController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    private readonly AutenticacaoService _auth;
    private readonly EmailService _email;
    private readonly IConfiguration _config;

    // Extensões de imagem aceitas no upload da foto de perfil
    private static readonly string[] ExtensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long TamanhoMaximoBytes = 3 * 1024 * 1024; // 3 MB

    public ContaController(AppDbContext context, IWebHostEnvironment env, AutenticacaoService auth, EmailService email, IConfiguration config)
    {
        _config = config;
        _context = context;
        _env = env;
        _auth = auth;
        _email = email;
    }

    // GET: /Conta
    public async Task<IActionResult> Index()
    {
        var config = await _context.ConfiguracoesConta.FirstOrDefaultAsync();
        return View(config ?? new ConfiguracaoConta());
    }

    // POST: /Conta/Editar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(ConfiguracaoConta model, IFormFile? foto)
    {
        // Remove a validação do campo de foto (é opcional e não faz parte do model postado como arquivo)
        ModelState.Remove(nameof(ConfiguracaoConta.FotoCaminho));
        ModelState.Remove(nameof(ConfiguracaoConta.FotoVersao));

        if (foto != null && foto.Length > 0)
        {
            var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
            if (!ExtensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError(string.Empty, "Formato de imagem não suportado. Use JPG, PNG ou WEBP.");
            }
            else if (foto.Length > TamanhoMaximoBytes)
            {
                ModelState.AddModelError(string.Empty, "A imagem precisa ter no máximo 3 MB.");
            }
        }

        var erroCor = TemaCor.Validar(model.CorPrincipal);
        if (erroCor != null)
        {
            ModelState.AddModelError(nameof(ConfiguracaoConta.CorPrincipal), erroCor);
        }

        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var config = await _context.ConfiguracoesConta.FirstOrDefaultAsync();
        var novaConfig = config == null;
        if (config == null) config = new ConfiguracaoConta();

        config.NomeExibicao = model.NomeExibicao;
        config.NomePainel = model.NomePainel;
        config.CorPrincipal = TemaCor.ParaGravar(model.CorPrincipal);
        config.EmailContato = string.IsNullOrWhiteSpace(model.EmailContato) ? null : model.EmailContato.Trim();

        if (foto != null && foto.Length > 0)
        {
            var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
            var pastaUploads = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(pastaUploads);

            var nomeArquivo = "perfil" + extensao;
            var caminhoFisico = Path.Combine(pastaUploads, nomeArquivo);

            using (var stream = new FileStream(caminhoFisico, FileMode.Create))
            {
                await foto.CopyToAsync(stream);
            }

            config.FotoCaminho = "/uploads/" + nomeArquivo;
            config.FotoVersao += 1;
        }

        if (novaConfig)
        {
            _context.ConfiguracoesConta.Add(config);
        }
        else
        {
            _context.Update(config);
        }

        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Configurações atualizadas com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Conta/TrocarSenha
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> TrocarSenha(string? senhaAtual, string? novaSenha, string? repetir)
    {
        if (!await _auth.SenhaConfereAsync(senhaAtual ?? ""))
        {
            TempData["Erro"] = "A senha atual está incorreta.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrEmpty(novaSenha) || novaSenha.Length < 10)
        {
            TempData["Erro"] = "A nova senha precisa ter pelo menos 10 caracteres.";
            return RedirectToAction(nameof(Index));
        }
        if (novaSenha != repetir)
        {
            TempData["Erro"] = "As duas senhas novas não são iguais.";
            return RedirectToAction(nameof(Index));
        }

        await _auth.DefinirSenhaAsync(novaSenha);
        TempData["Sucesso"] = "Senha alterada com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Conta/EnviarTeste  (confere se o envio de e-mail está funcionando)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarTeste()
    {
        var conta = await _context.ConfiguracoesConta.AsNoTracking().FirstOrDefaultAsync();
        if (conta == null || string.IsNullOrWhiteSpace(conta.EmailContato))
        {
            TempData["Erro"] = "Salve o e-mail da conta antes de enviar o teste.";
            return RedirectToAction(nameof(Index));
        }

        var erro = await _email.EnviarAsync(
            conta.EmailContato,
            "Teste de e-mail - " + Marca.Nome(conta.NomePainel, _config),
            "<p>Se você está lendo isto, o envio de e-mail do sistema está funcionando.</p>",
            "Se você está lendo isto, o envio de e-mail do sistema está funcionando.");

        if (erro == null)
        {
            TempData["Sucesso"] = "E-mail de teste enviado para " + conta.EmailContato + ". Confira a caixa de entrada e o spam.";
        }
        else
        {
            TempData["Erro"] = "Não foi possível enviar: " + erro;
        }
        return RedirectToAction(nameof(Index));
    }
}

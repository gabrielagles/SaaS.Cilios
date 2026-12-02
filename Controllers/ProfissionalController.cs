using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using SaaS.Cilios.Models;
using SaaS.Cilios.Services;

namespace SaaS.Cilios.Controllers;

// Cadastro das profissionais que aparecem na página de agendamento.
[Authorize]
public class ProfissionalController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public ProfissionalController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var lista = await _context.Profissionais
            .Include(p => p.Servicos)
            .OrderBy(p => p.Ordem).ThenBy(p => p.Nome)
            .ToListAsync();
        return View(lista);
    }

    public async Task<IActionResult> Create()
    {
        await CarregarServicosAsync();
        var proxOrdem = (await _context.Profissionais.MaxAsync(p => (int?)p.Ordem) ?? 0) + 1;
        return View("Form", new Profissional { Ordem = proxOrdem });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Profissional model, int[]? servicoIds, IFormFile? foto)
    {
        LimparCamposInternos();
        await ValidarFotoAsync(foto);

        if (!ModelState.IsValid)
        {
            await CarregarServicosAsync(servicoIds);
            return View("Form", model);
        }

        var nova = new Profissional
        {
            Nome = model.Nome.Trim(),
            Especialidade = Limpar(model.Especialidade),
            Ativo = model.Ativo,
            Ordem = model.Ordem,
            Servicos = await ServicosSelecionadosAsync(servicoIds)
        };
        _context.Profissionais.Add(nova);
        await _context.SaveChangesAsync();   // precisa do Id para nomear o arquivo

        if (foto is { Length: > 0 })
        {
            nova.FotoCaminho = await FotoUpload.SalvarAsync(foto, _env.WebRootPath, "profissionais", nova.Id.ToString());
            nova.FotoVersao = 1;
            await _context.SaveChangesAsync();
        }

        TempData["Sucesso"] = "Profissional cadastrada!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var p = await _context.Profissionais.Include(x => x.Servicos).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        await CarregarServicosAsync(p.Servicos.Select(s => s.Id).ToArray());
        return View("Form", p);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Profissional model, int[]? servicoIds, IFormFile? foto, bool removerFoto = false)
    {
        var existente = await _context.Profissionais.Include(x => x.Servicos).FirstOrDefaultAsync(x => x.Id == id);
        if (existente == null) return NotFound();

        LimparCamposInternos();
        await ValidarFotoAsync(foto);

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.FotoCaminho = existente.FotoCaminho;
            model.FotoVersao = existente.FotoVersao;
            await CarregarServicosAsync(servicoIds);
            return View("Form", model);
        }

        existente.Nome = model.Nome.Trim();
        existente.Especialidade = Limpar(model.Especialidade);
        existente.Ativo = model.Ativo;
        existente.Ordem = model.Ordem;
        existente.Servicos.Clear();
        existente.Servicos.AddRange(await ServicosSelecionadosAsync(servicoIds));

        if (foto is { Length: > 0 })
        {
            existente.FotoCaminho = await FotoUpload.SalvarAsync(foto, _env.WebRootPath, "profissionais", existente.Id.ToString());
            existente.FotoVersao += 1;
        }
        else if (removerFoto)
        {
            FotoUpload.Apagar(existente.FotoCaminho, _env.WebRootPath);
            existente.FotoCaminho = null;
            existente.FotoVersao += 1;
        }

        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Profissional atualizada!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var p = await _context.Profissionais.FindAsync(id);
        if (p == null) return NotFound();
        ViewBag.Futuros = await _context.Agendamentos.CountAsync(a =>
            a.ProfissionalId == id && a.Status != StatusAgendamento.Cancelado && a.DataHora >= DateTime.Now);
        return View(p);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var p = await _context.Profissionais.FindAsync(id);
        if (p != null)
        {
            // Os agendamentos dela continuam no histórico, sem profissional (regra do banco: SetNull).
            FotoUpload.Apagar(p.FotoCaminho, _env.WebRootPath);
            _context.Profissionais.Remove(p);
            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Profissional excluída.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- apoio ----------

    private void LimparCamposInternos()
    {
        ModelState.Remove(nameof(Profissional.Servicos));
        ModelState.Remove(nameof(Profissional.FotoCaminho));
        ModelState.Remove(nameof(Profissional.FotoVersao));
    }

    private async Task ValidarFotoAsync(IFormFile? foto)
    {
        if (foto is not { Length: > 0 }) return;
        var erro = await FotoUpload.ValidarAsync(foto);
        if (erro != null) ModelState.AddModelError(string.Empty, erro);
    }

    private async Task<List<Servico>> ServicosSelecionadosAsync(int[]? ids)
    {
        if (ids == null || ids.Length == 0) return new();
        return await _context.Servicos.Where(s => ids.Contains(s.Id)).ToListAsync();
    }

    private async Task CarregarServicosAsync(int[]? marcados = null)
    {
        ViewBag.Servicos = await _context.Servicos.OrderBy(s => s.Nome).ToListAsync();
        ViewBag.Marcados = new HashSet<int>(marcados ?? Array.Empty<int>());
    }

    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

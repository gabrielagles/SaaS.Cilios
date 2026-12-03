using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Services;
using SaaS.Cilios.Data;
using SaaS.Cilios.Models;

namespace SaaS.Cilios.Controllers;

[Authorize]
public class ServicoController : Controller
{
    private readonly AppDbContext _context;

    public ServicoController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var servicos = await _context.Servicos.OrderBy(s => s.Nome).ToListAsync();
        return View(servicos);
    }

    public IActionResult Create()
    {
        return View(new Servico());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Servico servico)
    {
        if (!Paleta.EhDeServico(servico.Cor))
            ModelState.AddModelError(nameof(Servico.Cor), "Escolha uma das cores da paleta.");
        else
            servico.Cor = servico.Cor.ToUpperInvariant();
        NormalizarDescricao(servico);

        if (ModelState.IsValid)
        {
            _context.Servicos.Add(servico);
            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Serviço cadastrado com sucesso!";
            return RedirectToAction(nameof(Index));
        }
        return View(servico);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var servico = await _context.Servicos.FindAsync(id);
        if (servico == null) return NotFound();
        // Serviços cadastrados antes da paleta rosé abrem com a cor mais próxima já marcada.
        servico.Cor = Paleta.CorServico(servico.Cor);
        return View(servico);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Servico servico)
    {
        if (id != servico.Id) return NotFound();

        if (!Paleta.EhDeServico(servico.Cor))
            ModelState.AddModelError(nameof(Servico.Cor), "Escolha uma das cores da paleta.");
        else
            servico.Cor = servico.Cor.ToUpperInvariant();
        NormalizarDescricao(servico);

        if (ModelState.IsValid)
        {
            _context.Update(servico);
            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Serviço atualizado com sucesso!";
            return RedirectToAction(nameof(Index));
        }
        return View(servico);
    }

    // O navegador envia a quebra de linha do textarea como \r\n (2 caracteres), mas o contador da tela conta 1.
    // Normaliza para \n e só então confere o limite, para o que a tela mostra ser o que vale.
    private void NormalizarDescricao(Servico servico)
    {
        var texto = servico.Descricao?.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        servico.Descricao = string.IsNullOrWhiteSpace(texto) ? null : texto;
        ModelState.Remove(nameof(Servico.Descricao));
        if (servico.Descricao is { Length: > 250 })
            ModelState.AddModelError(nameof(Servico.Descricao), "Use no máximo 250 caracteres");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var servico = await _context.Servicos.FirstOrDefaultAsync(s => s.Id == id);
        if (servico == null) return NotFound();
        return View(servico);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var servico = await _context.Servicos.FindAsync(id);
        if (servico != null)
        {
            var temAgendamentos = await _context.Agendamentos.AnyAsync(a => a.ServicoId == id);
            if (temAgendamentos)
            {
                servico.Ativo = false;
                _context.Update(servico);
                TempData["Sucesso"] = "Este serviço possui agendamentos vinculados, então foi apenas desativado.";
            }
            else
            {
                _context.Servicos.Remove(servico);
                TempData["Sucesso"] = "Serviço excluído com sucesso!";
            }
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}

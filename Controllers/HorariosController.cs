using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using SaaS.Cilios.Models;
using SaaS.Cilios.Services;
using System.Globalization;

namespace SaaS.Cilios.Controllers;

[Authorize]
public class HorariosController : Controller
{
    private readonly AppDbContext _context;

    public HorariosController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Horarios
    public async Task<IActionResult> Index()
    {
        return View(await MontarAsync());
    }

    // POST: /Horarios/SalvarSemana
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SalvarSemana(SemanaForm semana)
    {
        var (novos, erro) = SemanaHorarios.Ler(semana, profissionalId: null);

        if (erro != null)
        {
            ViewBag.ErroSemana = erro;
            return View("Index", await MontarAsync(diasPostados: semana.Dias));
        }

        // Só o horário do estúdio: os horários próprios das profissionais ficam como estão.
        _context.HorariosFuncionamento.RemoveRange(_context.HorariosFuncionamento.Where(h => h.ProfissionalId == null));
        _context.HorariosFuncionamento.AddRange(novos);
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = novos.Any()
            ? "Horários de atendimento salvos."
            : "Salvo. Nenhum dia está marcado como dia de atendimento.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Horarios/SalvarRegras
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SalvarRegras([Bind(Prefix = "Config")] ConfiguracaoAgenda config)
    {
        // WhatsApp e Instagram aceitam link colado; a validação é feita aqui, depois de normalizar.
        ModelState.Remove("Config.WhatsApp");
        ModelState.Remove("Config.Instagram");
        var whats = RedesSociais.WhatsApp(config.WhatsApp);
        var insta = RedesSociais.UsuarioInstagram(config.Instagram);
        if (!string.IsNullOrWhiteSpace(config.WhatsApp) && whats == null)
        {
            ModelState.AddModelError("Config.WhatsApp", "Informe o DDD e o número, ex.: (11) 99999-9999 ou o link wa.me.");
        }
        if (config.SinalWhatsApp && whats == null)
        {
            ModelState.AddModelError("Config.WhatsApp", "Para pedir o sinal pelo WhatsApp, preencha o número do WhatsApp.");
        }
        if (!string.IsNullOrWhiteSpace(config.Instagram) && insta == null)
        {
            ModelState.AddModelError("Config.Instagram", "Cole o link do perfil ou só o usuário, ex.: @seuestudio.");
        }

        if (!ModelState.IsValid)
        {
            return View("Index", await MontarAsync(configPostada: config));
        }

        var existente = await _context.ConfiguracoesAgenda.FirstOrDefaultAsync();
        if (existente == null)
        {
            existente = new ConfiguracaoAgenda();
            _context.ConfiguracoesAgenda.Add(existente);
        }

        existente.PresetRapidoMin = config.PresetRapidoMin;
        existente.PresetMedioMin = config.PresetMedioMin;
        existente.PresetDemoradoMin = config.PresetDemoradoMin;
        existente.IntervaloMin = config.IntervaloMin;
        existente.AntecedenciaHoras = config.AntecedenciaHoras;
        existente.DiasAFrente = config.DiasAFrente;
        existente.PassoMin = config.PassoMin;
        existente.CancelamentoHoras = config.CancelamentoHoras;
        existente.AgendaCompacta = config.AgendaCompacta;
        existente.AgendaCompactaMaxMin = config.AgendaCompactaMaxMin;
        existente.SinalWhatsApp = config.SinalWhatsApp;
        existente.SinalAviso = string.IsNullOrWhiteSpace(config.SinalAviso) ? null : config.SinalAviso.Trim();
        existente.WhatsApp = whats;
        existente.Instagram = insta;

        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Regras da agenda salvas.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Horarios/AdicionarBloqueio
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdicionarBloqueio(
        string? dataInicio, string? dataFim, string? horaInicio, string? horaFim, string? motivo, int? profissionalId)
    {
        if (profissionalId != null && !await _context.Profissionais.AnyAsync(p => p.Id == profissionalId))
        {
            TempData["Erro"] = "Profissional não encontrada.";
            return RedirectToAction(nameof(Index));
        }

        if (!DateTime.TryParseExact(dataInicio, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var di))
        {
            TempData["Erro"] = "Informe a data inicial do bloqueio.";
            return RedirectToAction(nameof(Index));
        }

        DateTime inicio;
        DateTime fim;
        var temHora = !string.IsNullOrWhiteSpace(horaInicio) || !string.IsNullOrWhiteSpace(horaFim);

        if (temHora)
        {
            // Com horário: bloqueia só aquela faixa, no dia da data inicial
            TimeSpan hi = default, hf = default;
            var ok = SemanaHorarios.TentarHora(horaInicio, out hi) && SemanaHorarios.TentarHora(horaFim, out hf) && hi < hf;
            if (!ok)
            {
                TempData["Erro"] = "Informe o horário de início e de fim (o início precisa ser antes do fim).";
                return RedirectToAction(nameof(Index));
            }
            inicio = di.Date + hi;
            fim = di.Date + hf;
        }
        else
        {
            // Sem horário: bloqueia os dias inteiros
            var df = di;
            if (!string.IsNullOrWhiteSpace(dataFim) &&
                !DateTime.TryParseExact(dataFim, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out df))
            {
                TempData["Erro"] = "A data final é inválida.";
                return RedirectToAction(nameof(Index));
            }
            if (df.Date < di.Date)
            {
                TempData["Erro"] = "A data final não pode ser antes da data inicial.";
                return RedirectToAction(nameof(Index));
            }
            inicio = di.Date;
            fim = df.Date.AddDays(1);
        }

        var texto = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        if (texto != null && texto.Length > 120) texto = texto.Substring(0, 120);

        _context.Bloqueios.Add(new BloqueioAgenda { Inicio = inicio, Fim = fim, Motivo = texto, ProfissionalId = profissionalId });
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Bloqueio adicionado.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Horarios/RemoverBloqueio
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoverBloqueio(int id)
    {
        var bloqueio = await _context.Bloqueios.FindAsync(id);
        if (bloqueio != null)
        {
            _context.Bloqueios.Remove(bloqueio);
            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Bloqueio removido.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- apoio ----------

    private async Task<HorariosViewModel> MontarAsync(
        List<DiaHorarioForm>? diasPostados = null, ConfiguracaoAgenda? configPostada = null)
    {
        var salvos = await _context.HorariosFuncionamento
            .Where(h => h.ProfissionalId == null)
            .OrderBy(h => h.DiaSemana).ThenBy(h => h.Inicio)
            .ToListAsync();

        var config = await _context.ConfiguracoesAgenda.FirstOrDefaultAsync();

        var agora = DateTime.Now;
        var bloqueios = await _context.Bloqueios
            .Include(b => b.Profissional)
            .Where(b => b.Fim > agora)
            .OrderBy(b => b.Inicio)
            .ToListAsync();

        return new HorariosViewModel
        {
            Dias = diasPostados ?? SemanaHorarios.ParaFormulario(salvos),
            Config = configPostada ?? config ?? new ConfiguracaoAgenda(),
            Bloqueios = bloqueios,
            HorariosSalvos = salvos.Any(),
            Profissionais = await _context.Profissionais.OrderBy(p => p.Ordem).ThenBy(p => p.Nome).ToListAsync()
        };
    }
}

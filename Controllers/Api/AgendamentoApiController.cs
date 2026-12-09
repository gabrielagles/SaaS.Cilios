using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using SaaS.Cilios.Models;

namespace SaaS.Cilios.Controllers.Api;

// Endpoint JSON usado pelo offline-sync.js para reenviar, quando a conexão
// voltar, os agendamentos que foram criados enquanto o celular estava sem
// internet (ficam guardados no IndexedDB do navegador até esse momento).
[Authorize]
[ApiController]
[Route("api/agendamentos")]
public class AgendamentoApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public AgendamentoApiController(AppDbContext context)
    {
        _context = context;
    }

    public class AgendamentoInput
    {
        public string ClienteNome { get; set; } = string.Empty;
        public string? ClienteTelefone { get; set; }
        public int ServicoId { get; set; }
        public int? ProfissionalId { get; set; }
        public DateTime DataHora { get; set; }
        public int DuracaoMinutos { get; set; }
        public decimal Valor { get; set; }
        public bool Concluido { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] AgendamentoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ClienteNome) || input.ServicoId <= 0)
        {
            return BadRequest(new { erro = "Dados incompletos." });
        }

        var servico = await _context.Servicos.FirstOrDefaultAsync(s => s.Id == input.ServicoId);
        if (servico == null)
        {
            return BadRequest(new { erro = "Serviço não encontrado." });
        }

        // Se o celular não mandou a duração (fila antiga), usa a do serviço.
        var duracao = input.DuracaoMinutos > 0 ? input.DuracaoMinutos : servico.DuracaoMinutos;
        duracao = Math.Clamp(duracao, 5, 720);

        // Profissional que não existe mais (apagada enquanto o celular estava offline) vira "sem profissional".
        int? profissionalId = input.ProfissionalId is int pid && await _context.Profissionais.AnyAsync(p => p.Id == pid) ? pid : null;
        if (profissionalId == null)
        {
            // Sem profissional informada e o estúdio só tem uma ativa: é dela.
            var ativas = await _context.Profissionais.Where(p => p.Ativo).Select(p => p.Id).Take(2).ToListAsync();
            if (ativas.Count == 1) profissionalId = ativas[0];
        }

        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteNome = input.ClienteNome,
            ClienteTelefone = input.ClienteTelefone,
            ServicoId = input.ServicoId,
            DataHora = input.DataHora,
            DuracaoMinutos = duracao,
            Valor = input.Valor,
            Concluido = input.Concluido,
            CriadoOffline = true
        };

        _context.Agendamentos.Add(agendamento);
        await _context.SaveChangesAsync();

        return Ok(new { id = agendamento.Id });
    }

    [HttpGet("servicos")]
    public async Task<IActionResult> ListarServicosAtivos()
    {
        var servicos = await _context.Servicos
            .Where(s => s.Ativo)
            .OrderBy(s => s.Nome)
            .Select(s => new { s.Id, s.Nome, s.Preco, s.Cor, s.DuracaoMinutos })
            .ToListAsync();

        return Ok(servicos);
    }
}

using System.ComponentModel.DataAnnotations;

namespace SaaS.Cilios.Models;

// Profissional do estúdio. A cliente escolhe a profissional primeiro na página pública (/agendar).
public class Profissional
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome")]
    [StringLength(80)]
    [Display(Name = "Nome")]
    public string Nome { get; set; } = string.Empty;

    // Texto curto que aparece embaixo do nome no card, ex.: "Lash designer".
    [StringLength(80)]
    [Display(Name = "Especialidade")]
    public string? Especialidade { get; set; }

    // Caminho dentro de wwwroot, ex.: "/uploads/profissionais/3.jpg". Nulo = mostra a inicial.
    public string? FotoCaminho { get; set; }

    // Incrementado a cada troca de foto, só para furar o cache do navegador.
    public int FotoVersao { get; set; }

    [Display(Name = "Aparece no agendamento online")]
    public bool Ativo { get; set; } = true;

    // Desligado = atende no horário do estúdio. Ligado = usa os horários próprios dela
    // (HorariosFuncionamento com ProfissionalId = Id).
    [Display(Name = "Horário próprio")]
    public bool HorarioProprio { get; set; }

    // Ordem dos cards na página pública (menor primeiro).
    [Range(0, 999, ErrorMessage = "Entre 0 e 999")]
    [Display(Name = "Ordem")]
    public int Ordem { get; set; }

    // Serviços que essa profissional faz. Vazio = faz todos os serviços ativos.
    public List<Servico> Servicos { get; set; } = new();

    public string Inicial => string.IsNullOrWhiteSpace(Nome) ? "?" : Nome.Trim()[..1].ToUpperInvariant();
}

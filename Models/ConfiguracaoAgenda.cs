using System.ComponentModel.DataAnnotations;

namespace SaaS.Cilios.Models;

// Regras da agenda. Só existe 1 linha nessa tabela (o sistema é de um único estúdio).
public class ConfiguracaoAgenda
{
    public int Id { get; set; }

    [Range(5, 600, ErrorMessage = "Entre 5 e 600 minutos")]
    [Display(Name = "Rápido (min)")]
    public int PresetRapidoMin { get; set; } = 30;

    [Range(5, 600, ErrorMessage = "Entre 5 e 600 minutos")]
    [Display(Name = "Médio (min)")]
    public int PresetMedioMin { get; set; } = 60;

    [Range(5, 600, ErrorMessage = "Entre 5 e 600 minutos")]
    [Display(Name = "Demorado (min)")]
    public int PresetDemoradoMin { get; set; } = 120;

    [Range(0, 120, ErrorMessage = "Entre 0 e 120 minutos")]
    [Display(Name = "Intervalo entre atendimentos (min)")]
    public int IntervaloMin { get; set; } = 10;

    [Range(0, 72, ErrorMessage = "Entre 0 e 72 horas")]
    [Display(Name = "Antecedência mínima (horas)")]
    public int AntecedenciaHoras { get; set; } = 2;

    [Range(1, 365, ErrorMessage = "Entre 1 e 365 dias")]
    [Display(Name = "Agendar até (dias à frente)")]
    public int DiasAFrente { get; set; } = 60;

    [Range(5, 120, ErrorMessage = "Entre 5 e 120 minutos")]
    [Display(Name = "Espaço entre horários oferecidos (min)")]
    public int PassoMin { get; set; } = 30;

    [Range(0, 168, ErrorMessage = "Entre 0 e 168 horas")]
    [Display(Name = "Cliente cancela até (horas antes)")]
    public int CancelamentoHoras { get; set; } = 12;

    // Agenda compacta: com uma cliente já marcada no dia, o agendamento online só oferece horários
    // que deixem no máximo AgendaCompactaMaxMin minutos parados antes ou depois de outro atendimento.
    // A primeira cliente do dia vê todos os horários. Não vale para o que é marcado no painel.
    [Display(Name = "Agenda compacta")]
    public bool AgendaCompacta { get; set; }

    [Range(30, 480, ErrorMessage = "Entre 30 minutos e 8 horas")]
    [Display(Name = "Tempo máximo parado entre clientes")]
    public int AgendaCompactaMaxMin { get; set; } = 120;

    // Sinal pelo WhatsApp: o sistema não lida com pagamento. Ligado, a cliente vê um aviso antes de confirmar
    // e, ao confirmar, é levada ao WhatsApp do estúdio pedindo o Pix do sinal.
    [Display(Name = "Pedir sinal pelo WhatsApp")]
    public bool SinalWhatsApp { get; set; }

    [StringLength(300, ErrorMessage = "Use no máximo 300 caracteres")]
    [Display(Name = "Aviso para a cliente")]
    public string? SinalAviso { get; set; }

    public const string SinalAvisoPadrao =
        "Para garantir sua vaga, pedimos um sinal. Depois de confirmar, você será levada ao WhatsApp para combinar o pagamento.";

    public string SinalAvisoTexto => string.IsNullOrWhiteSpace(SinalAviso) ? SinalAvisoPadrao : SinalAviso.Trim();

    [StringLength(20)]
    [Display(Name = "WhatsApp para contato")]
    public string? WhatsApp { get; set; }

    // Usuário do Instagram (sem o @). Aparece como ícone na página de agendamento.
    // O formulário aceita o link do perfil; HorariosController normaliza com RedesSociais antes de gravar.
    [StringLength(40)]
    [Display(Name = "Instagram")]
    public string? Instagram { get; set; }
}

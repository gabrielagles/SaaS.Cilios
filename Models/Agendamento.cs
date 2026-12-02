using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SaaS.Cilios.Models;

public class Agendamento
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome da cliente")]
    [StringLength(150)]
    [Display(Name = "Cliente")]
    public string ClienteNome { get; set; } = string.Empty;

    [Display(Name = "Telefone")]
    [StringLength(20)]
    public string? ClienteTelefone { get; set; }

    [Required(ErrorMessage = "Selecione o serviço")]
    [Display(Name = "Serviço")]
    public int ServicoId { get; set; }

    [ForeignKey(nameof(ServicoId))]
    public Servico? Servico { get; set; }

    // Profissional que atende. Nulo = agendamento sem profissional definida (ex.: os antigos);
    // esses ocupam o horário de todas as profissionais, por segurança.
    [Display(Name = "Profissional")]
    public int? ProfissionalId { get; set; }

    [ForeignKey(nameof(ProfissionalId))]
    public Profissional? Profissional { get; set; }

    [Required(ErrorMessage = "Informe a data e horário")]
    [Display(Name = "Data e Hora")]
    [DataType(DataType.DateTime)]
    public DateTime DataHora { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Informe o valor")]
    [Range(0, 99999, ErrorMessage = "Informe um valor válido")]
    [Display(Name = "Valor (R$)")]
    [DataType(DataType.Currency)]
    public decimal Valor { get; set; }

    // Cópia da duração do serviço no momento do agendamento. Se a duração do serviço mudar
    // depois, os agendamentos antigos mantêm o tempo original.
    [Required(ErrorMessage = "Informe a duração")]
    [Range(5, 720, ErrorMessage = "A duração deve ficar entre 5 e 720 minutos")]
    [Display(Name = "Duração (minutos)")]
    public int DuracaoMinutos { get; set; } = 60;

    [Display(Name = "Concluído")]
    public bool Concluido { get; set; } = false;

    // Cancelado libera o horário, mas o registro continua no histórico.
    public StatusAgendamento Status { get; set; } = StatusAgendamento.Confirmado;

    public OrigemAgendamento Origem { get; set; } = OrigemAgendamento.Admin;

    public DateTime? CanceladoEm { get; set; }

    // Identificador secreto do link de cancelamento da cliente (só os agendamentos online têm).
    [StringLength(40)]
    public string? CodigoPublico { get; set; }

    // Quando a cliente concordou com o uso dos dados (agendamentos feitos na página pública).
    public DateTime? ConsentimentoEm { get; set; }

    // Preenchido automaticamente quando o agendamento é criado offline
    // e sincronizado depois (fica marcado pra referência/depuração).
    public bool CriadoOffline { get; set; } = false;

    [NotMapped]
    public DateTime Fim => DataHora.AddMinutes(DuracaoMinutos);
}

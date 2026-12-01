using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace SaaS.Cilios.Models;

// Guarda as preferências de exibição do painel (só existe 1 linha nessa tabela,
// já que o sistema hoje é de uso pessoal/privado — não multi-empresa).
public class ConfiguracaoConta
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome a ser exibido")]
    [StringLength(60)]
    [Display(Name = "Seu nome (aparece na saudação)")]
    public string NomeExibicao { get; set; } = "Rafa";

    [Required(ErrorMessage = "Informe o nome do painel")]
    [StringLength(60)]
    [Display(Name = "Nome do estúdio (topo e tela de login)")]
    public string NomePainel { get; set; } = SaaS.Cilios.Services.Marca.Padrao;

    // Cor principal da agenda (#RRGGBB). Nulo = paleta padrão do Cílios. Validada em TemaCor antes de ser gravada.
    [StringLength(7)]
    [Display(Name = "Cor da agenda")]
    public string? CorPrincipal { get; set; }

    // Caminho relativo dentro de wwwroot, ex: "/uploads/perfil.jpg". Nulo = usa a inicial do nome.
    public string? FotoCaminho { get; set; }

    // Incrementado a cada troca de foto, só pra "furar" o cache do navegador na hora de mostrar a nova imagem.
    public int FotoVersao { get; set; } = 0;

    // Recebe o link do "esqueci a senha" e os avisos de agendamentos online.
    [EmailAddress(ErrorMessage = "Informe um e-mail válido")]
    [StringLength(150)]
    [Display(Name = "E-mail da conta")]
    public string? EmailContato { get; set; }

    // Hash da senha do painel quando ela é trocada pelo próprio sistema (tem prioridade sobre o arquivo de configuração).
    // [BindNever]: nunca vem de formulário.
    [BindNever]
    [StringLength(200)]
    public string? SenhaHash { get; set; }

    // Redefinição de senha: só o hash do token fica guardado, junto com a validade.
    [BindNever]
    [StringLength(100)]
    public string? ResetTokenHash { get; set; }

    [BindNever]
    public DateTime? ResetTokenExpiraEm { get; set; }
}

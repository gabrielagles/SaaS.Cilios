using System.Text.RegularExpressions;

namespace SaaS.Cilios.Models;

// Cores vindas do banco ou de formulário só entram em atributos style/CSS depois de passar por aqui.
// Só é aceito o formato #RRGGBB; qualquer outra coisa (inclusive tentativa de injetar CSS) vira o valor padrão.
public static class CorHelper
{
    private static readonly Regex Hex = new(@"^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    public const string PadraoServico = Services.Paleta.PadraoServico;

    public static bool Valida(string? cor) => cor != null && Hex.IsMatch(cor);

    // Cor de serviço segura para exibir: sempre uma cor da paleta rosé (ver Services/Paleta.cs).
    public static string Seguro(string? cor) => Services.Paleta.CorServico(cor);
}

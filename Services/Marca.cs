namespace SaaS.Cilios.Services;

// Nome exibido do estabelecimento (login, topo do painel, página pública, e-mails, app instalado).
// Ordem: 1) o nome que a dona escolheu em Conta → Nome do painel;
//        2) App:Nome do arquivo de configuração da instalação;
//        3) o nome do produto (Veloora).
// "Agenda" era o valor de fábrica antigo do Nome do painel, então conta como "não personalizado".
public static class Marca
{
    public const string Padrao = "Veloora";

    private static readonly string[] ValoresDeFabrica = { "Agenda", Padrao };

    public static bool Personalizado(string? nomePainel) =>
        !string.IsNullOrWhiteSpace(nomePainel) &&
        !ValoresDeFabrica.Contains(nomePainel.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Nome(string? nomePainel, IConfiguration cfg)
    {
        if (Personalizado(nomePainel)) return nomePainel!.Trim();
        var doArquivo = cfg["App:Nome"];
        return string.IsNullOrWhiteSpace(doArquivo) ? Padrao : doArquivo.Trim();
    }

    // Nome curto para o ícone do app instalado no celular.
    public static string NomeCurto(string? nomePainel, IConfiguration cfg)
    {
        if (Personalizado(nomePainel)) return nomePainel!.Trim();
        var curto = cfg["App:NomeCurto"];
        return string.IsNullOrWhiteSpace(curto) ? Nome(null, cfg) : curto.Trim();
    }
}

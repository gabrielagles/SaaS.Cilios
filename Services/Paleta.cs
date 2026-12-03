using System.Globalization;

namespace SaaS.Cilios.Services;

// Identidade visual: família rosé, blush e dusty rose sobre creme, com neutros quentes. Sem azul.
// É a única fonte de verdade das cores que podem ser escolhidas no sistema (cor da agenda e cor dos serviços).
// Os valores fixos da interface ficam em wwwroot/css/tema.css e precisam bater com as constantes abaixo.
public static class Paleta
{
    // Tokens fixos (iguais a tema.css)
    public const string Creme = "#FFF8F7";
    public const string Papel = "#FFFDFC";
    public const string Tinta = "#3B2A2E";
    public const string RoseProfundo = "#8E3B5B";
    public const string Rose = "#B35673";

    // Cores de destaque que o estabelecimento pode escolher para a agenda (Conta → Cor da agenda).
    public static readonly IReadOnlyList<(string Nome, string Hex)> Agenda = new[]
    {
        ("Rosé (padrão)", "#B35673"),
        ("Rosa antigo", "#A0656C"),
        ("Malva", "#9A6B85"),
        ("Vinho", "#8C3F55"),
        ("Terracota rosado", "#B0705E"),
        ("Nude", "#A07A6B"),
        ("Ameixa", "#7A4A60"),
    };

    // Cores para identificar serviços no calendário, na agenda do dia e na página pública.
    public static readonly IReadOnlyList<(string Nome, string Hex)> Servico = new[]
    {
        // rosas
        ("Rosé", "#B35673"),
        ("Rosa antigo", "#A0656C"),
        ("Dusty rose", "#D98BA2"),
        ("Blush", "#EDB9C6"),
        ("Rosa nude", "#DFAEAA"),
        // roxos e vinhos
        ("Orquídea", "#C77DA3"),
        ("Malva", "#9A6B85"),
        ("Vinho", "#8C3F55"),
        ("Ameixa", "#7A4A60"),
        // quentes
        ("Coral", "#DE8277"),
        ("Pêssego", "#ECAE93"),
        ("Rosé gold", "#C98B7E"),
        ("Terracota rosado", "#B0705E"),
        ("Cacau", "#7E5448"),
        // neutros
        ("Champanhe", "#C9A592"),
        ("Areia", "#D8C3A5"),
        ("Sálvia", "#8FA594"),
    };

    public const string PadraoServico = "#B35673";

    public static bool EhDaAgenda(string? cor) =>
        cor != null && Agenda.Any(c => string.Equals(c.Hex, cor, StringComparison.OrdinalIgnoreCase));

    public static bool EhDeServico(string? cor) =>
        cor != null && Servico.Any(c => string.Equals(c.Hex, cor, StringComparison.OrdinalIgnoreCase));

    // Cor de serviço pronta para exibir. Se o serviço foi cadastrado antes da paleta nova
    // (ex.: um azul ou um pink forte), mostra a cor mais próxima da paleta, sem mexer no banco.
    public static string CorServico(string? cor)
    {
        if (!Models.CorHelper.Valida(cor)) return PadraoServico;
        if (EhDeServico(cor)) return cor!.ToUpperInvariant();
        // Só os tons da família rosé entram nessa troca: um azul antigo vira malva/ameixa, nunca sálvia.
        var alvo = Ler(cor!);
        return Servico
            .Where(c => c.Hex is not ("#8FA594" or "#D8C3A5"))
            .OrderBy(c => Distancia(Ler(c.Hex), alvo))
            .First().Hex;
    }

    internal static (double R, double G, double B) Ler(string hex) => (
        int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    // Distância "redmean": aproximação simples da percepção humana de cor.
    private static double Distancia((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var rm = (a.R + b.R) / 2;
        var dr = a.R - b.R; var dg = a.G - b.G; var db = a.B - b.B;
        return (2 + rm / 256) * dr * dr + 4 * dg * dg + (2 + (255 - rm) / 256) * db * db;
    }
}

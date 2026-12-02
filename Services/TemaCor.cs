using System.Globalization;
using SaaS.Cilios.Models;

namespace SaaS.Cilios.Services;

// Tema de cor de cada estabelecimento. Recebe só a cor principal (#RRGGBB) e calcula as derivadas
// de modo que o texto continue legível (contraste mínimo de 4,5:1, regra AA do WCAG) em qualquer cor escolhida.
// O resultado é um bloco ":root { ... }" montado só com números hexadecimais gerados aqui,
// nunca com texto vindo do usuário. Por isso pode ser escrito direto na página.
public static class TemaCor
{
    public const string Padrao = Paleta.Rose;

    // Cores fixas da identidade (precisam bater com tema.css)
    private static readonly (double R, double G, double B) Creme = (0xFF, 0xF8, 0xF7);
    private static readonly (double R, double G, double B) Papel = (0xFF, 0xFD, 0xFC);
    private static readonly (double R, double G, double B) Tinta = (0x3B, 0x2A, 0x2E);
    private static readonly (double R, double G, double B) Branco = (255, 255, 255);

    private const double ContrasteTexto = 4.5;
    private const double ContrasteMinimoComCreme = 2.5;

    // Devolve null quando a cor é aceita (ou vazia = usar o padrão); senão, a mensagem de erro para a tela.
    public static string? Validar(string? cor)
    {
        if (string.IsNullOrWhiteSpace(cor)) return null;
        if (!CorHelper.Valida(cor) || !Paleta.EhDaAgenda(cor)) return "Escolha uma das cores da paleta.";
        if (Contraste(Ler(cor), Creme) < ContrasteMinimoComCreme)
            return "Essa cor é clara demais e some no fundo creme. Escolha uma mais forte.";
        return null;
    }

    // Normaliza o que vai para o banco: cor válida em maiúsculas, ou null quando é o padrão/vazio.
    public static string? ParaGravar(string? cor)
    {
        if (string.IsNullOrWhiteSpace(cor) || !CorHelper.Valida(cor) || !Paleta.EhDaAgenda(cor)) return null;
        var c = cor.ToUpperInvariant();
        return c == Padrao ? null : c;
    }

    // Cor do texto (tinta ou branco) que contrasta mais sobre a cor de um serviço (já levada para a paleta).
    public static string TextoSobre(string? cor)
    {
        var c = Ler(Paleta.CorServico(cor));
        return Contraste(Tinta, c) >= Contraste(Branco, c) ? Paleta.Tinta : "#FFFFFF";
    }

    public static string Css(string? cor)
    {
        var principal = CorHelper.Valida(cor) && Validar(cor) == null ? Ler(cor!) : Ler(Padrao);

        // versão da cor para TEXTO: escurece até passar de 4,5:1 sobre o creme e o papel
        var forte = principal;
        for (double t = 0; t < 1 && Math.Min(Contraste(forte, Creme), Contraste(forte, Papel)) < ContrasteTexto;)
        {
            t += 0.03;
            forte = Misturar(principal, (0, 0, 0), t);
        }

        // texto sobre a cor principal: tinta ou branco, o que contrastar mais
        var sobre = Contraste(Tinta, principal) >= Contraste(Branco, principal) ? Tinta : Branco;

        var suave = Misturar(principal, Papel, 0.86);

        return ":root{" +
               $"--brand:{Hex(principal)};" +
               $"--brand-strong:{Hex(forte)};" +
               $"--brand-soft:{Hex(suave)};" +
               $"--on-brand:{Hex(sobre)};" +
               "}";
    }

    private static (double R, double G, double B) Ler(string hex) => (
        int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    private static string Hex((double R, double G, double B) c) =>
        "#" + Byte(c.R) + Byte(c.G) + Byte(c.B);

    private static string Byte(double v) =>
        ((int)Math.Clamp(Math.Round(v, MidpointRounding.AwayFromZero), 0, 255)).ToString("X2", CultureInfo.InvariantCulture);

    private static (double R, double G, double B) Misturar((double R, double G, double B) a, (double R, double G, double B) b, double t) =>
        (a.R * (1 - t) + b.R * t, a.G * (1 - t) + b.G * t, a.B * (1 - t) + b.B * t);

    private static double Luminancia((double R, double G, double B) c)
    {
        static double F(double v)
        {
            v /= 255;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B);
    }

    private static double Contraste((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var la = Luminancia(a);
        var lb = Luminancia(b);
        if (la < lb) (la, lb) = (lb, la);
        return (la + 0.05) / (lb + 0.05);
    }
}

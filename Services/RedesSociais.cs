using System.Text.RegularExpressions;

namespace SaaS.Cilios.Services;

// Normaliza o que a dona do estúdio cola nos campos de WhatsApp e Instagram.
// Aceita link completo, "@usuario", "usuario", "wa.me/55...", "(11) 9...." e devolve um formato limpo.
public static class RedesSociais
{
    private static readonly Regex UsuarioInsta = new(@"^[A-Za-z0-9._]{1,30}$", RegexOptions.Compiled);
    private static readonly Regex LinkInsta = new(
        @"^(?:https?://)?(?:www\.|m\.)?instagram\.com/([^/?#]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // "https://www.instagram.com/studio.x/?hl=pt" → "studio.x". Null quando não dá para reconhecer.
    public static string? UsuarioInstagram(string? entrada)
    {
        if (string.IsNullOrWhiteSpace(entrada)) return null;
        var t = entrada.Trim();
        var link = LinkInsta.Match(t);
        if (link.Success) t = link.Groups[1].Value;
        t = t.TrimStart('@').TrimEnd('/');
        return UsuarioInsta.IsMatch(t) ? t : null;
    }

    // "wa.me/5511992069593", "+55 11 99206-9593", "11992069593" → "(11) 99206-9593".
    // Null quando não tem DDD + número.
    public static string? WhatsApp(string? entrada)
    {
        if (string.IsNullOrWhiteSpace(entrada)) return null;
        var d = new string(entrada.Where(char.IsDigit).ToArray());
        if (d.Length is 12 or 13 && d.StartsWith("55")) d = d[2..];   // tira o código do Brasil
        return d.Length switch
        {
            11 => $"({d[..2]}) {d.Substring(2, 5)}-{d[7..]}",
            10 => $"({d[..2]}) {d.Substring(2, 4)}-{d[6..]}",
            _ => null
        };
    }
}

namespace SaaS.Cilios.Services;

// Upload de fotos (profissionais). Aceita só JPG, PNG e WEBP de até 3 MB, e confere os primeiros
// bytes do arquivo: renomear um arquivo qualquer para ".jpg" não passa.
public static class FotoUpload
{
    public const long TamanhoMaximoBytes = 3 * 1024 * 1024;
    private static readonly string[] Extensoes = { ".jpg", ".jpeg", ".png", ".webp" };

    // Devolve null quando a foto pode ser usada; senão, a mensagem de erro para a tela.
    public static async Task<string?> ValidarAsync(IFormFile foto)
    {
        var ext = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!Extensoes.Contains(ext)) return "Formato de imagem não suportado. Use JPG, PNG ou WEBP.";
        if (foto.Length > TamanhoMaximoBytes) return "A imagem precisa ter no máximo 3 MB.";

        var cabecalho = new byte[12];
        await using var s = foto.OpenReadStream();
        var lidos = await s.ReadAsync(cabecalho);
        if (lidos < 12 || !EhImagem(cabecalho)) return "Esse arquivo não parece ser uma imagem válida.";
        return null;
    }

    // Grava em wwwroot/uploads/{pasta}/{nome}{ext}, apagando a versão anterior com outra extensão.
    // Devolve o caminho público, ex.: "/uploads/profissionais/3.jpg".
    public static async Task<string> SalvarAsync(IFormFile foto, string webRoot, string pasta, string nome)
    {
        var ext = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (ext == ".jpeg") ext = ".jpg";

        var dir = Path.Combine(webRoot, "uploads", pasta);
        Directory.CreateDirectory(dir);
        foreach (var antiga in Extensoes.Select(e => Path.Combine(dir, nome + e)))
        {
            if (File.Exists(antiga)) File.Delete(antiga);
        }

        await using (var destino = new FileStream(Path.Combine(dir, nome + ext), FileMode.Create))
        {
            await foto.CopyToAsync(destino);
        }
        return $"/uploads/{pasta}/{nome}{ext}";
    }

    public static void Apagar(string? caminhoPublico, string webRoot)
    {
        if (string.IsNullOrEmpty(caminhoPublico) || !caminhoPublico.StartsWith("/uploads/")) return;
        var fisico = Path.GetFullPath(Path.Combine(webRoot, caminhoPublico.TrimStart('/')));
        var raiz = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
        if (fisico.StartsWith(raiz) && File.Exists(fisico)) File.Delete(fisico);
    }

    private static bool EhImagem(byte[] b) =>
        (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) ||                                  // JPG
        (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) ||                  // PNG
        (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
         b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50);                  // WEBP
}

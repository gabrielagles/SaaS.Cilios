using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SaaS.Cilios.Services;

// Envio de e-mail pela API HTTP do SMTP transacional da Locaweb.
// O token fica no appsettings.Production.json (seção "Email"), nunca no repositório.
public class EmailService
{
    private const string UrlPadrao = "https://api.smtplw.com.br/v1/messages";

    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, IHttpClientFactory http, ILogger<EmailService> logger)
    {
        _config = config;
        _http = http;
        _logger = logger;
    }

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(_config["Email:ApiToken"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:RemetenteEmail"]);

    // Devolve null quando o e-mail foi enviado, ou o texto do erro quando não deu. Nunca lança exceção.
    // O parâmetro "texto" é mantido por compatibilidade; a API recebe apenas o corpo HTML.
    public async Task<string?> EnviarAsync(string para, string assunto, string html, string texto)
    {
        if (!Configurado) return "O envio de e-mail ainda não está configurado no servidor.";

        try
        {
            var token = _config["Email:ApiToken"]!;
            var url = string.IsNullOrWhiteSpace(_config["Email:ApiUrl"]) ? UrlPadrao : _config["Email:ApiUrl"]!;
            var remetente = _config["Email:RemetenteEmail"]!;

            var payload = JsonSerializer.Serialize(new
            {
                subject = assunto,
                from = remetente,
                to = new[] { para },
                body = html,
                headers = new Dictionary<string, string> { ["Content-Type"] = "text/html; charset=utf-8" }
            });

            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("x-auth-token", token);

            var cliente = _http.CreateClient();
            cliente.Timeout = TimeSpan.FromSeconds(15);
            using var resp = await cliente.SendAsync(req);

            if (resp.IsSuccessStatusCode) return null;

            var corpo = await resp.Content.ReadAsStringAsync();
            if (corpo.Length > 300) corpo = corpo[..300];
            _logger.LogError("Locaweb SMTP API respondeu {Status} ao enviar para {Para}: {Corpo}",
                (int)resp.StatusCode, para, corpo);
            return $"A API de e-mail respondeu {(int)resp.StatusCode}. {corpo}".Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mail para {Para}", para);
            return ex.Message;
        }
    }
}

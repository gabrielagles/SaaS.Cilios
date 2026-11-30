using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace SaaS.Cilios.Services;

// Envio de e-mail por SMTP. As credenciais ficam no appsettings.Production.json (seção "Email"),
// nunca no repositório.
public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(_config["Email:Host"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:Usuario"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:Senha"]);

    // Devolve null quando o e-mail foi enviado, ou o texto do erro quando não deu. Nunca lança exceção.
    public async Task<string?> EnviarAsync(string para, string assunto, string html, string texto)
    {
        if (!Configurado) return "O envio de e-mail ainda não está configurado no servidor.";

        try
        {
            var host = _config["Email:Host"]!;
            var usuario = _config["Email:Usuario"]!;
            var senha = _config["Email:Senha"]!;
            var porta = int.TryParse(_config["Email:Porta"], out var p) ? p : 587;
            var remetenteEmail = string.IsNullOrWhiteSpace(_config["Email:RemetenteEmail"])
                ? usuario
                : _config["Email:RemetenteEmail"]!;
            var remetenteNome = _config["Email:RemetenteNome"] ?? "Agenda";

            var mensagem = new MimeMessage();
            mensagem.From.Add(new MailboxAddress(remetenteNome, remetenteEmail));
            mensagem.To.Add(MailboxAddress.Parse(para));
            mensagem.Subject = assunto;
            mensagem.Body = new BodyBuilder { HtmlBody = html, TextBody = texto }.ToMessageBody();

            using var cliente = new SmtpClient();
            cliente.Timeout = 15000;
            await cliente.ConnectAsync(host, porta, SecureSocketOptions.Auto);
            await cliente.AuthenticateAsync(usuario, senha);
            await cliente.SendAsync(mensagem);
            await cliente.DisconnectAsync(true);

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mail para {Para}", para);
            return ex.Message;
        }
    }
}

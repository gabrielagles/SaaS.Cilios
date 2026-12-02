using Microsoft.EntityFrameworkCore;
using SaaS.Cilios.Data;
using SaaS.Cilios.Models;

namespace SaaS.Cilios.Services;

// Senha do painel. Ordem de prioridade:
//  1) hash guardado no banco (quando a senha foi trocada pelo próprio sistema);
//  2) AppLogin:SenhaHash do arquivo de configuração;
//  3) AppLogin:Senha (texto puro) do arquivo de configuração.
public class AutenticacaoService
{
    private const int MinutosValidadeToken = 30;

    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public AutenticacaoService(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<bool> SenhaConfereAsync(string senha)
    {
        var conta = await _context.ConfiguracoesConta.AsNoTracking().FirstOrDefaultAsync();

        if (!string.IsNullOrWhiteSpace(conta?.SenhaHash))
        {
            return SenhaHasher.Verificar(senha, conta.SenhaHash);
        }

        var hashArquivo = _config["AppLogin:SenhaHash"];
        if (!string.IsNullOrWhiteSpace(hashArquivo))
        {
            return SenhaHasher.Verificar(senha, hashArquivo);
        }

        return SenhaHasher.IgualSeguro(senha, _config["AppLogin:Senha"] ?? "");
    }

    public async Task DefinirSenhaAsync(string novaSenha)
    {
        var conta = await _context.ConfiguracoesConta.FirstOrDefaultAsync();
        if (conta == null)
        {
            conta = new ConfiguracaoConta();
            _context.ConfiguracoesConta.Add(conta);
        }

        conta.SenhaHash = SenhaHasher.Gerar(novaSenha);
        conta.ResetTokenHash = null;        // qualquer link pendente deixa de valer
        conta.ResetTokenExpiraEm = null;
        await _context.SaveChangesAsync();
    }

    // Cria o token do "esqueci a senha". Só devolve o token se o e-mail informado for o cadastrado
    // na conta e se não houver um pedido muito recente (evita encher a caixa de e-mail).
    public async Task<string?> CriarTokenRedefinicaoAsync(string email)
    {
        var conta = await _context.ConfiguracoesConta.FirstOrDefaultAsync();
        if (conta == null || string.IsNullOrWhiteSpace(conta.EmailContato)) return null;

        if (!string.Equals(conta.EmailContato.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase)) return null;

        // O token vale 30 minutos. Se ainda faltam mais de 28, o último foi gerado há menos de 2 minutos.
        if (conta.ResetTokenExpiraEm != null && conta.ResetTokenExpiraEm > DateTime.Now.AddMinutes(MinutosValidadeToken - 2))
        {
            return null;
        }

        var token = SenhaHasher.NovoToken();
        conta.ResetTokenHash = SenhaHasher.HashDoToken(token);
        conta.ResetTokenExpiraEm = DateTime.Now.AddMinutes(MinutosValidadeToken);
        await _context.SaveChangesAsync();
        return token;
    }

    public async Task<bool> TokenValidoAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;

        var conta = await _context.ConfiguracoesConta.AsNoTracking().FirstOrDefaultAsync();
        if (conta?.ResetTokenHash == null || conta.ResetTokenExpiraEm == null) return false;
        if (conta.ResetTokenExpiraEm < DateTime.Now) return false;

        return SenhaHasher.IgualSeguro(SenhaHasher.HashDoToken(token), conta.ResetTokenHash);
    }

    public async Task<bool> RedefinirComTokenAsync(string? token, string novaSenha)
    {
        if (!await TokenValidoAsync(token)) return false;

        await DefinirSenhaAsync(novaSenha);
        return true;
    }
}

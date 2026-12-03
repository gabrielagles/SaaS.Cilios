# Vários estúdios na mesma VPS

Cada estúdio é uma instalação separada, com:
- banco próprio (`cilios_<nome>`);
- usuário MySQL que só enxerga esse banco;
- pasta própria (`/var/www/cilios-<nome>`);
- serviço próprio (`cilios-<nome>`), numa porta só dele;
- subdomínio próprio, com SSL.

A produção da Rafaela (`prod`) e o ambiente de `teste` continuam exatamente como estão.

## Instalar os scripts na VPS (uma vez)

Depois do merge deste PR em `main`, atualize o código da produção e copie os scripts.
O `deploy.sh` antigo fica guardado como `.antigo`:

```bash
cd /var/www/cilios-src && git pull
D=$(dirname "$(which deploy.sh)"); cp "$D/deploy.sh" "$D/deploy.sh.antigo"
cp scripts/deploy.sh scripts/novo-estudio.sh scripts/configurar-marca.sh scripts/configurar-email.sh "$D/"
chmod +x "$D"/deploy.sh "$D"/novo-estudio.sh "$D"/configurar-*.sh
```

## Criar um estúdio

1. No painel do domínio, crie o subdomínio (ex.: `prima.veloora.com.br`) apontando para o IP da VPS, num registro do tipo **A**.
2. Na VPS:

```bash
novo-estudio.sh prima
```

O script pergunta o subdomínio, o nome do estúdio, o login e a senha do painel, e se deve usar o mesmo e-mail da produção. Depois mostra um resumo e só cria tudo se você confirmar. A senha do MySQL do estúdio é gerada sozinha. A senha do painel é gravada só como hash, nunca em texto.

No fim, ele mostra o endereço do painel e o da página de agendamento.

## Atualizar

| Comando | O que faz |
|---|---|
| `deploy.sh teste` | ambiente de teste (como antes) |
| `deploy.sh prod` | produção da Rafaela, com backup antes (como antes) |
| `deploy.sh prima` | só o estúdio `prima`, com backup antes |
| `deploy.sh todos` | produção e todos os estúdios, com um `git pull` só e backup de cada um |

Os backups dos estúdios ficam em `/var/backups/veloora/`. São mantidos os 15 mais recentes de cada estúdio.

## Outros comandos

- `configurar-marca.sh prima`: nome, subtítulo e título do login.
- `configurar-email.sh prima`: envio de e-mail, se não copiou o da produção.
- Logs do estúdio: `journalctl -u cilios-prima -n 50 --no-pager`.
- Credenciais do banco de cada estúdio: `/etc/veloora/<nome>.cnf` (só o root lê).

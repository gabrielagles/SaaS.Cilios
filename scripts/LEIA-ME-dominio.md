# Passar para o domínio veloora.com.br (Cloudflare com proxy)

Depois disto:

| Endereço | O que é |
|---|---|
| `https://rafaela.veloora.com.br` | produção (painel e `/agendar` da Rafaela) |
| `https://teste.veloora.com.br` | ambiente de teste |
| `https://agenda.agles.com.br/...` | continua funcionando: **redireciona** para o mesmo caminho em `rafaela.veloora.com.br` (bio do Instagram, links de cancelamento já enviados, app instalado) |

## 1. No Cloudflare

**a) DNS** (você já fez): `rafaela` e `teste`, tipo **A**, apontando para o IP da VPS, com **proxy ligado** (nuvem laranja).

**b) Certificado de origem**, que é grátis e vale 15 anos:
1. Abra **SSL/TLS → Servidor de origem → Criar certificado**.
2. Deixe "Gerar chave privada e CSR com o Cloudflare" e chave **RSA**.
3. Mantenha os nomes `*.veloora.com.br` e `veloora.com.br`. Validade: 15 anos. Clique em **Criar**.
4. Deixe a tela aberta: ela mostra o **Certificado de origem** e a **Chave privada**. A chave só aparece uma vez.

**c) Ainda NÃO mude o modo SSL.** Isso é feito no fim (passo 4).

## 2. Na VPS: colocar o certificado

```bash
mkdir -p /etc/ssl/veloora && chmod 700 /etc/ssl/veloora
```

```bash
nano /etc/ssl/veloora/origin.pem
```

Cole o **certificado de origem** inteiro, de `-----BEGIN CERTIFICATE-----` até `-----END CERTIFICATE-----`. Salve com Ctrl+O, Enter, Ctrl+X.

```bash
nano /etc/ssl/veloora/origin.key
```

Cole a **chave privada** inteira, de `-----BEGIN PRIVATE KEY-----` até `-----END PRIVATE KEY-----`, e salve.

```bash
chmod 600 /etc/ssl/veloora/origin.key
```

## 3. Na VPS: rodar a migração

Pegue os scripts atualizados. Depois do merge no `develop`, eles estão no código do teste:

```bash
cd /var/www/cilios-src-teste && git pull
```

```bash
D=$(dirname "$(which deploy.sh)"); cp scripts/migrar-veloora.sh scripts/novo-estudio.sh "$D/" && chmod +x "$D/migrar-veloora.sh" "$D/novo-estudio.sh"
```

```bash
migrar-veloora.sh
```

O script confere o certificado, mostra o que vai fazer e pede confirmação. Depois:
- guarda uma cópia de `/etc/nginx` e das configurações dos apps;
- faz o nginx enxergar o **IP real** de cada cliente atrás do Cloudflare, sem o qual o limite de tentativas bloquearia todas juntas;
- cria os sites `rafaela` e `teste` em veloora.com.br;
- transforma o `agenda.agles.com.br` em redirecionamento;
- atualiza o endereço dos apps (links de cancelamento e de "esqueci a senha").

Se o teste do nginx falhar, **ele volta tudo como estava sozinho**.

## 4. No Cloudflare: modo SSL

**SSL/TLS → Visão geral → Full (strict)**.

## 5. Conferir

- Abra `https://rafaela.veloora.com.br` e entre no painel.
- Abra `https://rafaela.veloora.com.br/agendar` no celular.
- Abra `https://agenda.agles.com.br/agendar`: tem que cair no endereço novo.

## Depois

- **Bio do Instagram**: trocar o link para `https://rafaela.veloora.com.br/agendar`. O antigo continua funcionando, mas o novo é o oficial.
- **App instalado no celular da Rafaela**: excluir e instalar de novo pelo endereço novo. Ela vai precisar entrar no painel de novo, porque o login é por endereço.
- **Estúdios novos**: `novo-estudio.sh <nome>` com o subdomínio `<nome>.veloora.com.br` já usa o certificado do Cloudflare (sem certbot). No Cloudflare, é só criar o registro **A** `<nome>` com proxy ligado.

## Voltar atrás

O fim do script mostra o comando exato. Ele é assim:

```bash
tar xzf /root/nginx-antes-veloora-DATA.tgz -C /etc && systemctl reload nginx
```

As configurações antigas dos apps ficam em `appsettings.Production.json.antes-veloora-DATA`. Copie de volta e reinicie o serviço.

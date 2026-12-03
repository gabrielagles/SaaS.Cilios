#!/bin/bash
# Cria a instalação de um estúdio novo nesta VPS.
# Uso:  sudo novo-estudio.sh <nome>        ex.: sudo novo-estudio.sh prima
#
# Cria, nesta ordem:
#   1. banco cilios_<nome> e usuário MySQL próprio (senha aleatória, só com acesso a esse banco)
#   2. /var/www/cilios-<nome>  (app publicado a partir de /var/www/cilios-src, o mesmo código da produção)
#   3. appsettings.Production.json  (banco, login do painel com a senha em hash, nome, endereço, e-mail)
#   4. serviço systemd cilios-<nome> numa porta livre
#   5. site no nginx + certificado SSL (certbot)
# Depois: deploy.sh <nome> atualiza só esse estúdio; deploy.sh todos atualiza produção + estúdios.
set -euo pipefail

# Caminhos (podem ser trocados por variável de ambiente, para teste fora da VPS)
SRC="${VELOORA_SRC:-/var/www/cilios-src}"
WWW="${VELOORA_WWW:-/var/www}"
ETC="${VELOORA_ETC:-/etc/veloora}"
UNITS="${VELOORA_UNITS:-/etc/systemd/system}"
NGINX="${VELOORA_NGINX:-/etc/nginx}"
PROD_CFG="${VELOORA_PROD_CFG:-/var/www/cilios/appsettings.Production.json}"
MYSQL_ROOT="${VELOORA_MYSQL_ROOT:-mysql -u root -p}"
SSL_DIR="${VELOORA_SSL:-/etc/ssl/veloora}"   # certificado de origem do Cloudflare (*.veloora.com.br)
# IPv6 nos sites do nginx. VELOORA_SEM_IPV6=1 só para testar em máquina sem IPv6.
V6_443="    listen [::]:443 ssl;"; V6_80="    listen [::]:80;"
[ -n "${VELOORA_SEM_IPV6:-}" ] && V6_443="" && V6_80=""

erro() { echo "ERRO: $*" >&2; exit 1; }
passo() { echo; echo ">>> $*"; }

NOME="${1:-}"
[[ "$NOME" =~ ^[a-z][a-z0-9-]{1,19}$ ]] || erro "informe um nome curto, só letras minúsculas, números e hífen (ex.: prima). Uso: $0 <nome>"
case "$NOME" in teste|prod|todos|src) erro "'$NOME' é um nome reservado. Escolha outro." ;; esac
[ "$(id -u)" = "0" ] || [ -n "${VELOORA_TESTE:-}" ] || erro "rode como root (sudo)."

OUT="$WWW/cilios-$NOME"
SVC="cilios-$NOME"
DB="cilios_${NOME//-/_}"
DBUSER="$DB"
CNF="$ETC/$NOME.cnf"

[ -d "$SRC" ] || erro "não achei o código em $SRC."
[ ! -e "$OUT" ] || erro "$OUT já existe. Esse estúdio já foi criado?"
[ ! -e "$UNITS/$SVC.service" ] || erro "o serviço $SVC já existe."

echo "Novo estúdio: $NOME"
echo "  pasta:   $OUT"
echo "  serviço: $SVC"
echo "  banco:   $DB"
echo
read -rp  "Subdomínio completo (ex.: prima.veloora.com.br): " SUB
[[ "$SUB" =~ ^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$ ]] || erro "subdomínio inválido: $SUB"
read -rp  "Nome do estúdio (aparece no login, ex.: Studio Ana Lima): " NOMEEXIB
[ -n "$NOMEEXIB" ] || erro "informe o nome do estúdio."
read -rp  "Subtítulo do login (ex.: Studio; Enter para nenhum): " SUBTIT
read -rp  "Usuário do painel (login): " USUARIO
[[ "$USUARIO" =~ ^[A-Za-z0-9._@-]{3,60}$ ]] || erro "usuário inválido (3 a 60 caracteres, sem espaços)."
read -rsp "Senha do painel (mínimo 10 caracteres, não aparece): " SENHA; echo
[ "${#SENHA}" -ge 10 ] || erro "a senha precisa ter pelo menos 10 caracteres."
read -rsp "Repita a senha: " SENHA2; echo
[ "$SENHA" = "$SENHA2" ] || erro "as senhas não são iguais."
unset SENHA2

COPIAR_EMAIL=n
if [ -f "$PROD_CFG" ]; then
  read -rp "Usar o mesmo envio de e-mail da produção? [S/n] " R
  [[ "${R:-S}" =~ ^[Ss]$ ]] && COPIAR_EMAIL=s
fi

# Porta livre: maior porta usada pelos serviços cilios* + 1 (mínimo 5002), pulando as ocupadas
PORTA=$(grep -ho '127\.0\.0\.1:[0-9]\+' "$UNITS"/cilios*.service 2>/dev/null | cut -d: -f2 | sort -n | tail -1 || true)
PORTA=$(( ${PORTA:-5001} + 1 )); [ "$PORTA" -lt 5002 ] && PORTA=5002
while command -v ss >/dev/null && ss -ltn 2>/dev/null | grep -q ":$PORTA "; do PORTA=$((PORTA + 1)); done

# DNS: só avisa (o certificado SSL depende disso)
IP_SUB=$(getent ahostsv4 "$SUB" 2>/dev/null | awk 'NR==1{print $1}' || true)
IPS_VPS=$(hostname -I 2>/dev/null || true)
if [ -z "$IP_SUB" ]; then
  echo "AVISO: $SUB ainda não aponta para nenhum IP. O SSL vai falhar até o DNS propagar."
elif [[ " $IPS_VPS " != *" $IP_SUB "* ]]; then
  echo "AVISO: $SUB aponta para $IP_SUB, que não parece ser esta VPS ($IPS_VPS)."
fi

echo
echo "Resumo: https://$SUB  ->  porta $PORTA  ->  $OUT  (banco $DB, login '$USUARIO')"
read -rp "Criar agora? [s/N] " OK
[[ "$OK" =~ ^[Ss]$ ]] || { echo "Nada foi criado."; exit 0; }

trap 'echo; echo "Parou no meio. Veja a mensagem acima. Para refazer do zero, remova o que já foi criado (pasta $OUT, serviço $SVC, banco $DB, $CNF)."' ERR

# 1. banco + usuário próprio ------------------------------------------------------------
passo "1/5 Banco $DB e usuário MySQL próprio (vai pedir a senha do root do MySQL)"
DBPASS=$(openssl rand -base64 30 | tr -dc 'A-Za-z0-9' | cut -c1-28)
$MYSQL_ROOT <<SQL
CREATE DATABASE \`$DB\` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER '$DBUSER'@'localhost' IDENTIFIED BY '$DBPASS';
GRANT ALL PRIVILEGES ON \`$DB\`.* TO '$DBUSER'@'localhost';
FLUSH PRIVILEGES;
SQL
mkdir -p "$ETC"; chmod 700 "$ETC"
umask 077
# [client] vale para mysql e mysqldump; "database" fica em [mysql] (o mysqldump não aceita essa opção)
printf '[client]\nuser=%s\npassword=%s\n\n[mysql]\ndatabase=%s\n' "$DBUSER" "$DBPASS" "$DB" > "$CNF"
umask 022
echo "ok (credenciais do backup em $CNF, só o root lê)"

# 2. publicar ---------------------------------------------------------------------------
passo "2/5 Publicando o app em $OUT (código de $SRC)"
( cd "$SRC" && dotnet publish -c Release -o "$OUT" --nologo -v q )
mkdir -p "$OUT/wwwroot/uploads"

# 3. configuração -----------------------------------------------------------------------
passo "3/5 Configuração (appsettings.Production.json)"
export F="$OUT/appsettings.Production.json" DB DBUSER DBPASS USUARIO SENHA NOMEEXIB SUBTIT SUB PROD_CFG COPIAR_EMAIL
python3 - <<'PY'
import base64, hashlib, json, os
e = os.environ
# Mesmo formato de Services/SenhaHasher.cs: pbkdf2-sha256$<iterações>$<salt b64>$<hash b64>
salt = os.urandom(16)
h = hashlib.pbkdf2_hmac("sha256", e["SENHA"].encode("utf-8"), salt, 210000, 32)
senha_hash = "pbkdf2-sha256$210000$" + base64.b64encode(salt).decode() + "$" + base64.b64encode(h).decode()
d = {
    "ConnectionStrings": {
        "DefaultConnection": f"Server=localhost;Database={e['DB']};User={e['DBUSER']};Password={e['DBPASS']}"
    },
    "AppLogin": {"Usuario": e["USUARIO"], "SenhaHash": senha_hash},
    "App": {
        "Nome": e["NOMEEXIB"],
        "NomeCurto": e["NOMEEXIB"],
        "Subtitulo": e["SUBTIT"],
        "TituloLogin": "ACESSO",
        "UrlBase": "https://" + e["SUB"],
    },
    "Logging": {"LogLevel": {"Default": "Warning", "Microsoft.AspNetCore": "Warning"}},
    "AllowedHosts": "*",
}
if e["COPIAR_EMAIL"] == "s":
    with open(e["PROD_CFG"], encoding="utf-8") as fh:
        prod = json.load(fh)
    if "Email" in prod:
        d["Email"] = prod["Email"]
with open(e["F"], "w", encoding="utf-8") as fh:
    json.dump(d, fh, indent=2, ensure_ascii=False)
PY
unset SENHA DBPASS
python3 -m json.tool "$F" >/dev/null && echo "JSON ok"
if [ -z "${VELOORA_TESTE:-}" ]; then
  chown -R www-data:www-data "$OUT/wwwroot/uploads"
  chown www-data:www-data "$F"
fi
chmod 640 "$F"

# 4. serviço ----------------------------------------------------------------------------
passo "4/5 Serviço $SVC na porta $PORTA"
cat > "$UNITS/$SVC.service" <<UNIT
[Unit]
Description=Veloora - $NOMEEXIB ($NOME)
After=network.target mysql.service

[Service]
WorkingDirectory=$OUT
ExecStart=/usr/bin/dotnet $OUT/SaaS.Cilios.dll
Restart=always
RestartSec=5
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:$PORTA

[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable --now "$SVC"
CODIGO=000
for _ in $(seq 1 30); do
  CODIGO=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORTA/Account/Login" || true)
  [ "$CODIGO" = "200" ] && break
  sleep 1
done
[ "$CODIGO" = "200" ] || erro "o app não respondeu na porta $PORTA. Veja: journalctl -u $SVC -n 50 --no-pager"
echo "ok: app respondendo (as tabelas do banco foram criadas)"

# 5. nginx + SSL ------------------------------------------------------------------------
passo "5/5 nginx e certificado SSL para $SUB"
PROXY="        proxy_pass http://127.0.0.1:$PORTA;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection keep-alive;"
SSL_OK=s
if [[ "$SUB" == *.veloora.com.br ]] && [ -f "$SSL_DIR/origin.pem" ] && [ -f "$SSL_DIR/origin.key" ]; then
  # Atrás do Cloudflare: usa o certificado de origem *.veloora.com.br (sem certbot).
  # O http -> https de *.veloora.com.br já está no site "veloora" (migrar-veloora.sh).
  cat > "$NGINX/sites-available/$SVC" <<SITE
server {
    listen 443 ssl;
$V6_443
    server_name $SUB;

    ssl_certificate     $SSL_DIR/origin.pem;
    ssl_certificate_key $SSL_DIR/origin.key;

    client_max_body_size 5m;

    location / {
$PROXY
        proxy_set_header X-Forwarded-Proto https;
    }
}
SITE
  ln -sf "$NGINX/sites-available/$SVC" "$NGINX/sites-enabled/$SVC"
  nginx -t
  systemctl reload nginx
  echo "ok (certificado do Cloudflare; no Cloudflare, crie o registro A de $SUB com proxy ligado)"
else
  cat > "$NGINX/sites-available/$SVC" <<SITE
server {
    listen 80;
$V6_80
    server_name $SUB;

    client_max_body_size 5m;

    location / {
$PROXY
        proxy_set_header X-Forwarded-Proto \$scheme;
    }
}
SITE
  ln -sf "$NGINX/sites-available/$SVC" "$NGINX/sites-enabled/$SVC"
  nginx -t
  systemctl reload nginx
  certbot --nginx -d "$SUB" --redirect --non-interactive --agree-tos || SSL_OK=n
fi

trap - ERR
echo
echo "================================================================"
echo " Estúdio '$NOME' criado."
echo "   Painel:       https://$SUB"
echo "   Agendamento:  https://$SUB/agendar"
echo "   Login:        $USUARIO"
echo
if [ "$SSL_OK" = "n" ]; then
  echo " ATENÇÃO: o certificado SSL não foi emitido (o DNS já aponta para cá?)."
  echo " Quando o DNS propagar, rode:  certbot --nginx -d $SUB --redirect"
  echo
fi
echo " Próximos passos:"
echo "   - entrar no painel e cadastrar serviços, horários e profissionais;"
[ "$COPIAR_EMAIL" = "s" ] || echo "   - configurar o envio de e-mail:  configurar-email.sh $NOME"
echo "   - atualizar no futuro:  deploy.sh $NOME   (ou deploy.sh todos)"
echo "================================================================"

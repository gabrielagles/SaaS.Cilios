#!/bin/bash
# Passa a produção e o teste para o domínio veloora.com.br (atrás do Cloudflare com proxy).
# Uso:  sudo migrar-veloora.sh
#
#   produção (porta 5000)  ->  https://rafaela.veloora.com.br
#   teste    (porta 5001)  ->  https://teste.veloora.com.br
#   https://agenda.agles.com.br/...  ->  redireciona (301) para https://rafaela.veloora.com.br/...
#
# Antes de rodar: o certificado de origem do Cloudflare em /etc/ssl/veloora/origin.pem e origin.key
# (veja scripts/LEIA-ME-dominio.md). O script:
#   - guarda uma cópia de /etc/nginx e das configurações dos apps;
#   - configura o nginx para enxergar o IP real das clientes (CF-Connecting-IP), senão o limite de
#     tentativas por IP trata todas as clientes como uma só;
#   - cria os sites novos, transforma o endereço antigo em redirecionamento e atualiza o App:UrlBase;
#   - testa o nginx antes de aplicar; se algo falhar, volta tudo como estava.
set -euo pipefail

DOMINIO="veloora.com.br"
HOST_PROD="${HOST_PROD:-rafaela.$DOMINIO}"
HOST_TESTE="${HOST_TESTE:-teste.$DOMINIO}"
ANTIGO="${ANTIGO:-agenda.agles.com.br}"
PORTA_PROD=5000
PORTA_TESTE=5001

NGINX="${VELOORA_NGINX:-/etc/nginx}"
SSL_DIR="${VELOORA_SSL:-/etc/ssl/veloora}"
APP_PROD="${VELOORA_APP_PROD:-/var/www/cilios}"
APP_TESTE="${VELOORA_APP_TESTE:-/var/www/cilios-teste}"
CERT="$SSL_DIR/origin.pem"
KEY="$SSL_DIR/origin.key"
SITE_ANTIGO="$NGINX/sites-available/cilios"
QUANDO=$(date +%F-%H%M)
# IPv6 (como no site atual). VELOORA_SEM_IPV6=1 só para testar em máquina sem IPv6.
V6_443="    listen [::]:443 ssl;"; V6_80="    listen [::]:80;"
[ -n "${VELOORA_SEM_IPV6:-}" ] && V6_443="" && V6_80=""

erro() { echo "ERRO: $*" >&2; exit 1; }
passo() { echo; echo ">>> $*"; }

[ "$(id -u)" = "0" ] || [ -n "${VELOORA_TESTE:-}" ] || erro "rode como root (sudo)."

# ---------- conferências -------------------------------------------------------------------
[ -f "$CERT" ] && [ -f "$KEY" ] || erro "não achei $CERT e $KEY. Crie o certificado de origem no Cloudflare (LEIA-ME-dominio.md)."
openssl x509 -in "$CERT" -noout >/dev/null 2>&1 || erro "$CERT não é um certificado válido (colou o texto inteiro, com BEGIN/END?)."
openssl pkey -in "$KEY" -noout >/dev/null 2>&1 || erro "$KEY não é uma chave válida."
[ "$(openssl x509 -in "$CERT" -noout -pubkey | openssl sha256)" = "$(openssl pkey -in "$KEY" -pubout | openssl sha256)" ] \
  || erro "o certificado e a chave não combinam (são de pares diferentes)."
openssl x509 -in "$CERT" -noout -ext subjectAltName 2>/dev/null | grep -q "\*\.$DOMINIO" \
  || erro "o certificado não cobre *.$DOMINIO. Ao criar no Cloudflare, mantenha *.$DOMINIO e $DOMINIO."
[ -f "$SITE_ANTIGO" ] || erro "não achei $SITE_ANTIGO (site atual do $ANTIGO)."
[ -f "$APP_PROD/appsettings.Production.json" ] || erro "não achei a configuração da produção em $APP_PROD."
[ -e "$NGINX/sites-available/veloora" ] && erro "$NGINX/sites-available/veloora já existe. A migração já foi feita?"

echo "Vai configurar:"
echo "  https://$HOST_PROD   -> produção (porta $PORTA_PROD)"
echo "  https://$HOST_TESTE  -> teste    (porta $PORTA_TESTE)"
echo "  https://$ANTIGO      -> redireciona para https://$HOST_PROD"
read -rp "Continuar? [s/N] " OK
[[ "$OK" =~ ^[Ss]$ ]] || { echo "Nada foi alterado."; exit 0; }

# ---------- cópia de segurança --------------------------------------------------------------
passo "Cópia de segurança"
BACKUP="${VELOORA_BACKUP_DIR:-/root}/nginx-antes-veloora-$QUANDO.tgz"
tar czf "$BACKUP" -C "$(dirname "$NGINX")" "$(basename "$NGINX")"
for app in "$APP_PROD" "$APP_TESTE"; do
  [ -f "$app/appsettings.Production.json" ] && cp -p "$app/appsettings.Production.json" "$app/appsettings.Production.json.antes-veloora-$QUANDO"
done
echo "nginx: $BACKUP"

desfazer() {
  echo; echo "Algo deu errado. Voltando o nginx como estava..."
  rm -rf "$NGINX"; tar xzf "$BACKUP" -C "$(dirname "$NGINX")"
  echo "nginx restaurado. Nada foi recarregado; o site continua como antes."
  exit 1
}
trap desfazer ERR

# ---------- 1. IP real das clientes ---------------------------------------------------------
passo "1/4 IP real das clientes (faixas de IP do Cloudflare)"
IPS=$( { curl -fsS --max-time 10 https://www.cloudflare.com/ips-v4; echo; curl -fsS --max-time 10 https://www.cloudflare.com/ips-v6; } 2>/dev/null | grep -E '^[0-9a-f:.]+/[0-9]+$' || true)
if [ "$(echo "$IPS" | grep -c /)" -lt 10 ]; then
  echo "(sem acesso à lista do Cloudflare agora; usando a lista conhecida)"
  IPS="173.245.48.0/20
103.21.244.0/22
103.22.200.0/22
103.31.4.0/22
141.101.64.0/18
108.162.192.0/18
190.93.240.0/20
188.114.96.0/20
197.234.240.0/22
198.41.128.0/17
162.158.0.0/15
104.16.0.0/13
104.24.0.0/14
172.64.0.0/13
131.0.72.0/22
2400:cb00::/32
2606:4700::/32
2803:f800::/32
2405:b500::/32
2405:8100::/32
2a06:98c0::/29
2c0f:f248::/32"
fi
{
  echo "# Gerado por migrar-veloora.sh: com o proxy do Cloudflare, o IP real da cliente vem em CF-Connecting-IP."
  echo "$IPS" | sed 's/^/set_real_ip_from /; s/$/;/'
  echo "real_ip_header CF-Connecting-IP;"
} > "$NGINX/conf.d/cloudflare-realip.conf"
echo "ok ($(echo "$IPS" | grep -c /) faixas)"

# ---------- 2. sites novos ------------------------------------------------------------------
passo "2/4 Sites novos em $DOMINIO"
bloco() {   # bloco <host> <porta>
cat <<SITE
server {
    listen 443 ssl;
$V6_443
    server_name $1;

    ssl_certificate     $CERT;
    ssl_certificate_key $KEY;

    client_max_body_size 5m;

    location / {
        proxy_pass http://127.0.0.1:$2;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection keep-alive;
    }
}

SITE
}
{
  echo "# Gerado por migrar-veloora.sh. Estúdios novos ficam em arquivos próprios (novo-estudio.sh)."
  bloco "$HOST_PROD" "$PORTA_PROD"
  bloco "$HOST_TESTE" "$PORTA_TESTE"
  cat <<SITE
# http -> https para qualquer endereço do domínio
server {
    listen 80;
$V6_80
    server_name $DOMINIO *.$DOMINIO;
    return 301 https://\$host\$request_uri;
}
SITE
} > "$NGINX/sites-available/veloora"
ln -sf "$NGINX/sites-available/veloora" "$NGINX/sites-enabled/veloora"
echo "ok"

# ---------- 3. endereço antigo vira redirecionamento -----------------------------------------
passo "3/4 $ANTIGO passa a redirecionar para $HOST_PROD"
export SITE_ANTIGO HOST_PROD
python3 - <<'PY'
import os, re
p = os.environ["SITE_ANTIGO"]
s = open(p, encoding="utf-8").read()
# troca o "location / { proxy_pass ... }" pelo redirecionamento, mantendo o resto (SSL do certbot etc.)
novo, n = re.subn(r"location\s+/\s*\{[^{}]*proxy_pass[^{}]*\}",
                  "location / {\n        return 301 https://" + os.environ["HOST_PROD"] + "$request_uri;\n    }",
                  s, count=1)
if n != 1:
    raise SystemExit("não encontrei o bloco 'location /' com proxy_pass em " + p)
open(p, "w", encoding="utf-8").write(novo)
PY
echo "ok"

passo "Testando a configuração do nginx"
nginx -t
trap - ERR

systemctl reload nginx
echo "nginx recarregado"

# ---------- 4. endereço dos apps ------------------------------------------------------------
passo "4/4 Endereço (App:UrlBase) dos apps: links de cancelamento e de senha"
atualizar_url() {   # atualizar_url <pasta do app> <host> <serviço>
  local f="$1/appsettings.Production.json"
  [ -f "$f" ] || { echo "(sem $f, pulando)"; return 0; }
  F="$f" URL="https://$2" python3 - <<'PY'
import json, os
f = os.environ["F"]
d = json.load(open(f, encoding="utf-8"))
d.setdefault("App", {})["UrlBase"] = os.environ["URL"]
with open(f, "w", encoding="utf-8") as fh:   # mesmo arquivo: dono e permissões continuam
    json.dump(d, fh, indent=2, ensure_ascii=False)
PY
  systemctl restart "$3"
  echo "$3: https://$2"
}
atualizar_url "$APP_PROD" "$HOST_PROD" cilios
atualizar_url "$APP_TESTE" "$HOST_TESTE" cilios-teste
sleep 8

# ---------- conferência ---------------------------------------------------------------------
passo "Conferência (direto no servidor)"
for h in "$HOST_PROD" "$HOST_TESTE"; do
  c=$(curl -sk --noproxy '*' -o /dev/null -w '%{http_code}' --resolve "$h:443:127.0.0.1" "https://$h/Account/Login" || true)
  echo "  https://$h/Account/Login -> $c"
done
loc=$(curl -sk --noproxy '*' -o /dev/null -w '%{redirect_url}' --resolve "$ANTIGO:443:127.0.0.1" "https://$ANTIGO/agendar" || true)
echo "  https://$ANTIGO/agendar -> $loc"

echo
echo "================================================================"
echo " Pronto. Agora, no Cloudflare: SSL/TLS -> modo \"Full (strict)\"."
echo " Teste no celular: https://$HOST_PROD/agendar"
echo " Se precisar voltar atrás:"
echo "   tar xzf $BACKUP -C $(dirname "$NGINX") && systemctl reload nginx"
echo "   (as configurações antigas dos apps ficaram em appsettings.Production.json.antes-veloora-$QUANDO)"
echo "================================================================"

#!/bin/bash
# Uso: configurar-email.sh teste|prod|<nome do estúdio>
set -e
case "${1:-}" in
  teste) DIR=/var/www/cilios-teste; SVC=cilios-teste ;;
  prod)  DIR=/var/www/cilios; SVC=cilios ;;
  *)
    if [[ "${1:-}" =~ ^[a-z][a-z0-9-]{1,19}$ ]] && [ -f "/etc/systemd/system/cilios-$1.service" ]; then
      DIR="/var/www/cilios-$1"; SVC="cilios-$1"
    else
      echo "Uso: $0 teste|prod|<nome do estúdio>"; exit 1
    fi ;;
esac
F="$DIR/appsettings.Production.json"
[ -f "$F" ] || { echo "Não achei $F"; exit 1; }

read -rsp "Token da API Locaweb (não aparece ao digitar): " TOKEN; echo
read -rp  "E-mail remetente (domínio autorizado no SMTP Locaweb): " REMET
read -rp  "URL base do site (ex: https://agenda.agles.com.br): " URLBASE

export F TOKEN REMET URLBASE
python3 - <<'PY'
import json, os
f = os.environ["F"]
with open(f, encoding="utf-8") as fh:
    d = json.load(fh)
d["Email"] = {
    "ApiToken": os.environ["TOKEN"],
    "ApiUrl": "https://api.smtplw.com.br/v1/messages",
    "RemetenteEmail": os.environ["REMET"],
}
d.setdefault("App", {})["UrlBase"] = os.environ["URLBASE"].rstrip("/")
with open(f, "w", encoding="utf-8") as fh:
    json.dump(d, fh, indent=2, ensure_ascii=False)
PY
unset TOKEN
chown www-data:www-data "$F"; chmod 640 "$F"
python3 -m json.tool "$F" >/dev/null && echo "JSON ok"
systemctl restart "$SVC"
sleep 4
systemctl is-active "$SVC"

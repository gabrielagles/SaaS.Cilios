#!/bin/bash
# Uso: configurar-marca.sh teste|prod|<nome do estúdio>   (define o nome exibido no login, título e ícone do iPhone)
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
read -rp "Nome completo (ex: Rafaela Lavieri Beauty): " NOME
read -rp "Nome curto no ícone do iPhone (ex: Agenda Rafaela): " CURTO
read -rp "Subtítulo do login (ex: Studio; Enter para nenhum): " SUB
read -rp "Título da caixa de login (ex: BEAUTY BOSS): " TIT
export F NOME CURTO SUB TIT
python3 - <<'PY'
import json, os
f = os.environ["F"]
d = json.load(open(f, encoding="utf-8"))
app = d.setdefault("App", {})
app["Nome"] = os.environ["NOME"]
app["NomeCurto"] = os.environ["CURTO"] or os.environ["NOME"]
app["Subtitulo"] = os.environ["SUB"]
app["TituloLogin"] = os.environ["TIT"] or "ACESSO"
json.dump(d, open(f, "w", encoding="utf-8"), indent=2, ensure_ascii=False)
PY
chown www-data:www-data "$F"; chmod 640 "$F"
python3 -m json.tool "$F" >/dev/null && echo "JSON ok"
systemctl restart "$SVC"; sleep 4; systemctl is-active "$SVC"

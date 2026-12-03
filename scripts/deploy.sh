#!/bin/bash
# Atualiza uma instalação (ou todas) com o código mais recente.
# Uso:  deploy.sh teste        ambiente de teste (branch do /var/www/cilios-src-teste)
#       deploy.sh prod         produção (Rafaela) — faz backup antes
#       deploy.sh <nome>       um estúdio criado com novo-estudio.sh — faz backup antes
#       deploy.sh todos        produção + todos os estúdios (um git pull só)
set -uo pipefail

ETC="${VELOORA_ETC:-/etc/veloora}"
UNITS="${VELOORA_UNITS:-/etc/systemd/system}"
BACKUPS="${VELOORA_BACKUPS:-/var/backups/veloora}"

uso() { echo "uso: deploy.sh teste|prod|todos|<nome do estúdio>"; exit 1; }

# Define SRC, OUT e SVC de uma instalação. Estúdios usam o mesmo código da produção.
resolver() {
  case "$1" in
    teste) SRC=/var/www/cilios-src-teste; OUT=/var/www/cilios-teste; SVC=cilios-teste ;;
    prod)  SRC=/var/www/cilios-src;       OUT=/var/www/cilios;       SVC=cilios ;;
    *)
      [[ "$1" =~ ^[a-z][a-z0-9-]{1,19}$ ]] && [ -f "$UNITS/cilios-$1.service" ] || return 1
      SRC=/var/www/cilios-src; OUT="/var/www/cilios-$1"; SVC="cilios-$1" ;;
  esac
}

# Backup do banco antes de atualizar (teste não tem backup)
backup() {
  case "$1" in
    teste) return 0 ;;
    prod)  /usr/local/bin/backup-cilios.sh ;;
    *)
      local cnf="$ETC/$1.cnf" db arq
      [ -f "$cnf" ] || { echo "Não achei $cnf (credenciais do banco de '$1')."; return 1; }
      db=$(awk -F= '$1=="database"{print $2}' "$cnf")
      mkdir -p "$BACKUPS"; chmod 700 "$BACKUPS"
      arq="$BACKUPS/$1-$(date +%F-%H%M).sql.gz"
      mysqldump --defaults-extra-file="$cnf" --single-transaction --no-tablespaces "$db" | gzip > "$arq" || return 1
      echo ">>> backup: $arq"
      # mantém os 15 backups mais recentes desse estúdio
      ls -1t "$BACKUPS/$1-"*.sql.gz 2>/dev/null | tail -n +16 | xargs -r rm -f
      ;;
  esac
}

publicar() {
  systemctl stop "$SVC"
  if (cd "$SRC" && dotnet publish -c Release -o "$OUT"); then
    echo ">>> publish OK"
  else
    echo ">>> ERRO no publish, veja as mensagens acima"
  fi
  mkdir -p "$OUT/wwwroot/uploads"
  chown -R www-data:www-data "$OUT/wwwroot/uploads"
  systemctl start "$SVC"
  sleep 8
  echo ">>> $SVC: $(systemctl is-active "$SVC")"
}

ALVO="${1:-}"
[ -n "$ALVO" ] || uso

if [ "$ALVO" = "todos" ]; then
  LISTA="prod"
  for cnf in "$ETC"/*.cnf; do [ -e "$cnf" ] && LISTA="$LISTA $(basename "$cnf" .cnf)"; done
  echo ">>> instalações: $LISTA"
  (cd /var/www/cilios-src && git pull) || { echo "git pull falhou. Deploy cancelado."; exit 1; }
  FALHAS=""
  for n in $LISTA; do
    echo; echo "======== $n ========"
    resolver "$n" || { echo "'$n' não encontrado, pulando."; FALHAS="$FALHAS $n"; continue; }
    if backup "$n"; then publicar; else echo "Backup de '$n' falhou. Esse estúdio NÃO foi atualizado."; FALHAS="$FALHAS $n"; fi
  done
  echo; [ -z "$FALHAS" ] && echo ">>> todas atualizadas." || echo ">>> com problema:$FALHAS"
  exit 0
fi

resolver "$ALVO" || { echo "Instalação '$ALVO' não encontrada."; uso; }
backup "$ALVO" || { echo "Backup falhou. Deploy cancelado."; exit 1; }
(cd "$SRC" && git pull) || { echo "git pull falhou. Deploy cancelado."; exit 1; }
publicar

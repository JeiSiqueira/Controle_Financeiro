#!/usr/bin/env bash
# =========================================================
# Backup do MySQL do Controle Financeiro (VPS)
#
# Instalado pelo workflow "Deploy API" em ~/controlefinanceiro/backup.sh e
# executado:
#   - todo dia às 03:15 (horário do servidor) pelo cron do usuário de deploy;
#   - antes de cada deploy da API (protege contra migrations destrutivas).
#
# Gera ~/backups/controlefinanceiro/controlefinanceiro_AAAA-MM-DD_HHMMSS.sql.gz
# e apaga os arquivos com mais de KEEP_DAYS dias (padrão 14).
#
# Uso manual:  ~/controlefinanceiro/backup.sh
# Log do cron: ~/backups/controlefinanceiro/backup.log
# =========================================================
set -euo pipefail

APP_DIR="$(cd "$(dirname "$0")" && pwd)"
BACKUP_DIR="${BACKUP_DIR:-$HOME/backups/controlefinanceiro}"
KEEP_DAYS="${KEEP_DAYS:-14}"

umask 077
mkdir -p "$BACKUP_DIR"
chmod 700 "$BACKUP_DIR"
cd "$APP_DIR"

FILE="$BACKUP_DIR/controlefinanceiro_$(date +%F_%H%M%S).sql.gz"
TMP="$FILE.partial"
trap 'rm -f "$TMP"' EXIT

echo "[$(date '+%F %T')] Iniciando backup..."

# MYSQL_PWD evita a senha na linha de comando (e o aviso do mysqldump)
docker compose -f docker-compose.prod.yml exec -T db sh -c \
  'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" exec mysqldump -uroot --single-transaction --routines --triggers --events --no-tablespaces --databases "$MYSQL_DATABASE"' \
  | gzip > "$TMP"

# Confere se o arquivo está íntegro e se o dump chegou ao fim
gzip -t "$TMP"
gunzip -c "$TMP" | tail -n 1 | grep -q 'Dump completed' \
  || { echo "ERRO: dump incompleto" >&2; exit 1; }

mv "$TMP" "$FILE"
find "$BACKUP_DIR" -name 'controlefinanceiro_*.sql.gz' -mtime +"$KEEP_DAYS" -delete

echo "[$(date '+%F %T')] Backup OK: $FILE ($(du -h "$FILE" | cut -f1))"

#!/usr/bin/env bash
# Respaldo completo de la base RanchoVa (archivo .bak con fecha) dentro de deploy/respaldos.
# Uso:  bash deploy/respaldar.sh
set -euo pipefail
CARPETA="$(cd "$(dirname "$0")" && pwd)"
source "$CARPETA/.env"
ARCHIVO="RanchoVa_$(date +%Y%m%d_%H%M%S).bak"
docker compose -f "$CARPETA/docker-compose.yml" --env-file "$CARPETA/.env" exec -T base \
  /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SQL_CLAVE" -C -b \
  -Q "BACKUP DATABASE [RanchoVa] TO DISK = N'/respaldos/$ARCHIVO' WITH INIT, COMPRESSION"
test -s "$CARPETA/respaldos/$ARCHIVO" || { echo "El respaldo quedó vacío" >&2; exit 1; }
# Se conservan los últimos 14 respaldos
ls -1t "$CARPETA"/respaldos/RanchoVa_*.bak | tail -n +15 | xargs -r rm -f
echo "Respaldo listo: deploy/respaldos/$ARCHIVO"

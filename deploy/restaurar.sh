#!/usr/bin/env bash
# Restaura un respaldo .bak de deploy/respaldos. Detiene la API mientras tanto.
# Uso:  bash deploy/restaurar.sh RanchoVa_20261221_030000.bak
set -euo pipefail
CARPETA="$(cd "$(dirname "$0")" && pwd)"
ARCHIVO="${1:?Indicá el archivo .bak (ls deploy/respaldos)}"
source "$CARPETA/.env"
test -s "$CARPETA/respaldos/$ARCHIVO" || { echo "No existe deploy/respaldos/$ARCHIVO" >&2; exit 1; }
read -r -p "Esto reemplaza la base actual por $ARCHIVO. ¿Seguir? (si/no) " r
[ "$r" = "si" ] || exit 0
COMPOSE="docker compose -f $CARPETA/docker-compose.yml --env-file $CARPETA/.env"
$COMPOSE stop api
$COMPOSE exec -T base /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SQL_CLAVE" -C -b -Q \
  "ALTER DATABASE [RanchoVa] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [RanchoVa] FROM DISK = N'/respaldos/$ARCHIVO' WITH REPLACE; ALTER DATABASE [RanchoVa] SET MULTI_USER;"
$COMPOSE start api
echo "Restaurado $ARCHIVO. Probá el ingreso y una venta (prueba de humo)."

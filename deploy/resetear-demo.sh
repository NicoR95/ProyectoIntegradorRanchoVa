#!/usr/bin/env bash
# Vuelve la base del servidor académico a cero y la regenera con datos de demostración.
# Hace un respaldo antes, borra la base RanchoVa y reinicia la API, que vuelve a aplicar las migraciones,
# crea el Administrador (con una contraseña temporal NUEVA), el cajero de prueba, el catálogo y el historial.
# Uso:  bash deploy/resetear-demo.sh
set -euo pipefail
CARPETA="$(cd "$(dirname "$0")" && pwd)"
source "$CARPETA/.env"
COMPOSE="docker compose -f $CARPETA/docker-compose.yml --env-file $CARPETA/.env"

echo "Esto BORRA todos los datos de RanchoVa (ventas, cajas, productos y usuarios) y genera datos de demostración."
read -r -p "Escribí RESETEAR para seguir: " r
[ "$r" = "RESETEAR" ] || { echo "Cancelado."; exit 0; }

bash "$CARPETA/respaldar.sh" || echo "(No se pudo respaldar: puede que la base todavía no exista)"
$COMPOSE stop api
$COMPOSE exec -T base /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SQL_CLAVE" -C -b -Q \
  "IF DB_ID('RanchoVa') IS NOT NULL BEGIN ALTER DATABASE [RanchoVa] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [RanchoVa]; END"
$COMPOSE start api

echo "Generando la base y los datos de demostración (puede tardar uno o dos minutos)…"
for i in $(seq 1 60); do
  if $COMPOSE logs --since 5m api 2>/dev/null | grep -q "Datos de prueba: historial"; then break; fi
  sleep 3
done
sleep 5
$COMPOSE logs --since 5m api | grep -E "Aplicando|Base de datos|Administrador inicial|Datos de prueba" || true
echo
echo "Listo. Ingresá con las contraseñas temporales de arriba (te va a pedir cambiarlas)."

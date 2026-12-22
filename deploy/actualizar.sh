#!/usr/bin/env bash
# Actualiza RanchoVa! a la última versión de main (o a la etiqueta indicada), con respaldo previo.
# Uso:  bash deploy/actualizar.sh            (main)
#       bash deploy/actualizar.sh v1.0-entrega-ort
set -euo pipefail
CARPETA="$(cd "$(dirname "$0")" && pwd)"
VERSION="${1:-main}"
cd "$CARPETA/.."

echo "Versión actual: $(git rev-parse --short HEAD)" | tee -a "$CARPETA/despliegues.log"
bash "$CARPETA/respaldar.sh"
git fetch --all --tags
git checkout "$VERSION"
[ "$VERSION" = "main" ] && git pull --ff-only
docker compose -f "$CARPETA/docker-compose.yml" --env-file "$CARPETA/.env" up -d --build
docker image prune -f
echo "$(date '+%F %T') desplegado $(git rev-parse --short HEAD) ($VERSION)" | tee -a "$CARPETA/despliegues.log"
sleep 10
curl -fsS http://127.0.0.1:5080/api/salud && echo " ← API OK"

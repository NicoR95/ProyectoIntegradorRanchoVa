#!/usr/bin/env bash
# Primera instalación de RanchoVa! en una instancia Ubuntu 24.04 de AWS Lightsail.
# Uso (en el servidor, dentro del repositorio clonado):
#   sudo bash deploy/instalar.sh ranchova.com tu-correo@ejemplo.com
set -euo pipefail

DOMINIO="${1:?Falta el dominio. Uso: sudo bash deploy/instalar.sh <dominio> <correo>}"
CORREO="${2:?Falta el correo para el certificado HTTPS}"
CARPETA="$(cd "$(dirname "$0")" && pwd)"

echo "== 1/6 Paquetes del sistema =="
apt-get update -y
apt-get install -y ca-certificates curl git nginx certbot python3-certbot-nginx ufw

echo "== 2/6 Docker Engine y Docker Compose =="
if ! command -v docker >/dev/null; then
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo "$VERSION_CODENAME") stable" > /etc/apt/sources.list.d/docker.list
  apt-get update -y
  apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
fi
usermod -aG docker "${SUDO_USER:-ubuntu}" || true

echo "== 3/6 Memoria de intercambio (2 GB) para compilar sin quedarse sin RAM =="
if ! swapon --show | grep -q /swapfile; then
  fallocate -l 2G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile
  echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi

echo "== 4/6 Firewall: solo SSH, HTTP y HTTPS =="
ufw allow OpenSSH
ufw allow 'Nginx Full'
ufw --force enable

echo "== 5/6 Contenedores =="
if [ ! -f "$CARPETA/.env" ]; then
  echo "Falta $CARPETA/.env — copiá .env.example como .env y completalo antes de seguir." >&2
  exit 1
fi
mkdir -p "$CARPETA/respaldos"
chmod 777 "$CARPETA/respaldos"   # SQL Server corre con su propio usuario dentro del contenedor
docker compose -f "$CARPETA/docker-compose.yml" --env-file "$CARPETA/.env" up -d --build

echo "   Respaldo automático diario a las 03:00"
# (sin «|| true», «crontab -l» sin tareas previas cortaba el script por set -e)
{ crontab -l 2>/dev/null | grep -v respaldar.sh || true; echo "0 3 * * * bash $CARPETA/respaldar.sh >> $CARPETA/respaldos/cron.log 2>&1"; } | crontab -

echo "== 6/6 Nginx y certificado HTTPS (Let's Encrypt) =="
sed "s/DOMINIO/$DOMINIO/g" "$CARPETA/nginx-ranchova.conf" > /etc/nginx/sites-available/ranchova
ln -sf /etc/nginx/sites-available/ranchova /etc/nginx/sites-enabled/ranchova
rm -f /etc/nginx/sites-enabled/default
nginx -t && systemctl reload nginx
certbot --nginx -d "$DOMINIO" -d "www.$DOMINIO" --non-interactive --agree-tos -m "$CORREO" --redirect

echo
echo "Listo. Verificá:  curl -s https://$DOMINIO/api/salud"
echo "Contraseña temporal del Administrador:  docker compose -f $CARPETA/docker-compose.yml logs api | grep -i 'temporal'"

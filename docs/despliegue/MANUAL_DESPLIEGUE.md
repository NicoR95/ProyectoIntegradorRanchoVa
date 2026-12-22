# Manual de despliegue — RanchoVa!

Procedimiento para instalar, configurar, verificar, actualizar y recuperar RanchoVa! en AWS Lightsail con dominio propio y HTTPS. Está dirigido al alumno, a un docente o a un responsable técnico con conocimientos básicos de Linux y Docker. Los secretos se muestran siempre con valores de ejemplo: los reales viven solo en el archivo `deploy/.env` del servidor.

## 1. Arquitectura de despliegue

La versión productiva corre en una instancia Linux (Ubuntu 24.04) de AWS Lightsail. Nginx, instalado en el servidor, recibe las conexiones HTTPS, sirve el front-end y deriva `/api` a la API. La API ASP.NET Core, el front-end compilado y SQL Server corren en contenedores administrados con Docker Compose. Los datos, los adjuntos de facturas y los respaldos se guardan en volúmenes persistentes.

| Componente | Función | Verificación principal |
|---|---|---|
| AWS Lightsail (Ubuntu 24.04, 4 GB) | Servidor productivo | Instancia activa y acceso SSH |
| IP estática + dominio | Dirección pública fija y nombre del sitio | El dominio resuelve a la IP estática |
| Nginx + Let's Encrypt | HTTPS, redirección desde HTTP, proxy inverso | Certificado válido y respuesta 200 |
| Contenedor `web` (Nginx + React) | Interfaz compilada con Vite | Carga la pantalla de ingreso |
| Contenedor `api` (ASP.NET Core .NET 10) | API REST, reglas de negocio, JWT | `GET /api/salud` responde `ok` |
| Contenedor `base` (SQL Server 2022 Express) | Persistencia relacional | Contenedor saludable y migraciones aplicadas |
| Volúmenes `datos-sql`, `archivos`, carpeta `respaldos` | Datos, adjuntos y respaldos | Persisten al reiniciar los contenedores |

Solo los puertos 22 (SSH), 80 y 443 quedan abiertos. La API escucha en `127.0.0.1:5080`, el front-end en `127.0.0.1:8081` y SQL Server no publica ningún puerto: no se puede llegar a ellos desde Internet si no es a través de Nginx.

Archivos del repositorio que intervienen:

| Archivo | Para qué sirve |
|---|---|
| `backend/Dockerfile` | Compila y publica la API en una imagen con el runtime de ASP.NET Core |
| `frontend/Dockerfile`, `frontend/nginx.conf` | Compila el front-end y lo sirve con Nginx (rutas de React) |
| `deploy/docker-compose.yml` | Define los tres servicios, volúmenes y variables |
| `deploy/.env.example` | Plantilla de variables y secretos |
| `deploy/nginx-ranchova.conf` | Sitio de Nginx del servidor (proxy y encabezados de seguridad) |
| `deploy/instalar.sh` | Primera instalación completa |
| `deploy/actualizar.sh` | Actualización con respaldo previo |
| `deploy/respaldar.sh`, `deploy/restaurar.sh` | Respaldo y restauración de la base |

## 2. Requisitos previos

- Cuenta de AWS con un medio de pago asociado.
- El código en el repositorio público de GitHub, con la versión a desplegar integrada en `main` (o una etiqueta).
- Un correo para el aviso de vencimiento del certificado.
- En la PC: un navegador. La consola SSH de Lightsail funciona desde el navegador, así que no hace falta instalar nada más.

## 3. Crear el servidor en AWS Lightsail

1. Entrar a <https://lightsail.aws.amazon.com> con la cuenta de AWS.
2. **Create instance**:
   - Región: la más cercana con buena latencia (por ejemplo `us-east-1`, Virginia, o `sa-east-1`, São Paulo).
   - Plataforma **Linux/Unix**, blueprint **OS Only → Ubuntu 24.04 LTS**.
   - Plan **Medium, 4 GB RAM, 2 vCPU, 80 GB SSD** (SQL Server necesita al menos 2 GB libres).
   - Nombre: `ranchova-prod`. **Create instance**.
3. **Networking → Create static IP**, asociarla a `ranchova-prod`. Anotar la IP (por ejemplo `3.92.10.20`).
4. En la instancia, pestaña **Networking → IPv4 Firewall**: dejar SSH (22) y HTTP (80) y **agregar HTTPS (443)**. Se recomienda restringir SSH a la IP propia o a la consola de Lightsail.
5. Pestaña **Snapshots**: activar **Automatic snapshots** (copia diaria de todo el disco).

## 4. Registrar el dominio y apuntarlo al servidor

1. En Lightsail, **Domains & DNS → Register domain**. Buscar el nombre (por ejemplo `ranchova.com`) y completar la compra. Queda registrado en Amazon Route 53.
2. **Domains & DNS → Create DNS zone** para el dominio (si no se creó sola).
3. En la zona, agregar dos registros:
   - **A**, nombre `@`, valor: la IP estática.
   - **A**, nombre `www`, valor: la IP estática.
4. Esperar a que resuelva. Desde cualquier PC: `nslookup ranchova.com` debe devolver la IP estática (suele tardar de minutos a una hora).

> El certificado HTTPS solo se puede emitir cuando el dominio ya apunta a la IP.

## 5. Obtener el código en el servidor

1. En la instancia, botón **Connect using SSH** (abre una terminal en el navegador).
2. Clonar el repositorio y posicionarse en la versión estable:

```bash
cd ~
git clone https://github.com/NicoR95/ProyectoIntegradorRanchoVa.git ranchova
cd ranchova
git checkout main        # o la etiqueta académica, por ejemplo v1.0-entrega-ort
git log -1 --oneline     # anotar el commit que se despliega
```

## 6. Configurar variables y secretos

```bash
cp deploy/.env.example deploy/.env
nano deploy/.env
chmod 600 deploy/.env
```

| Variable | Finalidad | Ejemplo seguro |
|---|---|---|
| `DOMINIO` | Dominio público (también define el origen CORS) | `ranchova.com` |
| `SQL_CLAVE` | Contraseña del usuario `sa` de SQL Server | `<clave_larga_y_segura>` |
| `JWT_CLAVE` | Clave HMAC para firmar los tokens (32 caracteres o más) | `<clave_larga_aleatoria>` |
| `ADMIN_USUARIO`, `ADMIN_NOMBRE` | Administrador que se crea con la base vacía | `nrepetto` |
| `DATOS_DE_PRUEBA` | `true` en el servidor académico: carga el catálogo de ejemplo y el usuario `cajero` | `true` |

Para generar claves aleatorias: `openssl rand -base64 48`. La de SQL Server no puede llevar `;`, comillas ni `$`.

## 7. Instalación y puesta en marcha

Un solo comando instala Docker, Nginx, Certbot, el firewall, 2 GB de memoria de intercambio y el respaldo diario. Después compila las imágenes, levanta los contenedores y pide el certificado:

```bash
sudo bash deploy/instalar.sh ranchova.com tu-correo@ejemplo.com
```

Lo que hace, en orden:

1. Instala los paquetes del sistema, Docker Engine y Docker Compose.
2. Crea el archivo de intercambio y habilita el firewall (`ufw`: SSH, 80 y 443).
3. Ejecuta `docker compose up -d --build`. SQL Server arranca primero; cuando responde, la API aplica sola las migraciones de Entity Framework y crea el Administrador inicial.
4. Programa el respaldo diario de la base a las 03:00.
5. Instala el sitio de Nginx y ejecuta Certbot, que emite el certificado de Let's Encrypt, configura la redirección de HTTP a HTTPS y deja la renovación automática.

Comandos de referencia para seguir el arranque:

```bash
cd ~/ranchova/deploy
docker compose ps
docker compose logs --tail=200 api
docker compose logs api | grep -i temporal    # contraseña temporal del Administrador
```

En el primer ingreso con el Administrador, el sistema obliga a cambiar la contraseña temporal (CU-01).

## 8. Configuración de Nginx y HTTPS

El sitio (`/etc/nginx/sites-available/ranchova`) hace lo siguiente:

1. Atiende el dominio y `www` en los puertos 80 y 443.
2. Deriva `/api/` a `127.0.0.1:5080` (API) y todo lo demás a `127.0.0.1:8081` (front-end).
3. Pasa los encabezados `Host`, `X-Forwarded-For` y `X-Forwarded-Proto`, para que la API conozca la IP real del cliente (límite de intentos de ingreso) y sepa que la conexión fue por HTTPS.
4. Agrega encabezados de seguridad (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`), compresión gzip y un límite de 6 MB por pedido (adjuntos de hasta 5 MB).
5. Certbot agrega el certificado y la redirección de HTTP a HTTPS. Para probar la renovación: `sudo certbot renew --dry-run`.

## 9. Verificación posterior al despliegue

| Control | Procedimiento | Resultado esperado | Acción si falla |
|---|---|---|---|
| Contenedores | `docker compose ps` | `base` (healthy), `api` y `web` en ejecución, sin reinicios | Revisar `docker compose logs` y el `.env` |
| HTTPS | Abrir `http://ranchova.com` | Redirige a `https://` con candado válido | Revisar DNS, puerto 443 y `certbot certificates` |
| Front-end | Abrir el dominio en ventana privada | Pantalla de ingreso sin errores | Revisar el contenedor `web` y Nginx |
| API | `curl https://ranchova.com/api/salud` | `{"estado":"ok",...}` | Revisar logs de `api` y el proxy |
| Base de datos | `docker compose logs api \| grep -i "Base de datos"` | «Base de datos al día» | Revisar `SQL_CLAVE` y el contenedor `base` |
| Ingreso | Entrar con el Administrador | Pide cambiar la contraseña y entra al panel | Revisar `JWT_CLAVE` |
| Permisos | Entrar como `cajero` | No ve Usuarios, Ajustes ni Anular venta | Revisar políticas de autorización |
| Prueba de humo | Abrir caja, vender, ver Ventas y Movimientos, cerrar caja | Todo se registra y el arqueo cierra | Revisar logs de `api` |

## 10. Procedimiento de actualización

```bash
cd ~/ranchova
bash deploy/actualizar.sh                    # última versión de main
bash deploy/actualizar.sh v1.0-entrega-ort   # o una etiqueta concreta
```

El script registra el commit actual, hace un respaldo de la base, descarga la versión pedida, reconstruye las imágenes, levanta los servicios (las migraciones nuevas se aplican solas), limpia imágenes viejas, anota el despliegue en `deploy/despliegues.log` y consulta `/api/salud`. Después hay que repetir la prueba de humo del punto 9.

## 11. Respaldo y restauración

- **Automático:** todos los días a las 03:00 (`deploy/respaldos/RanchoVa_AAAAMMDD_HHMMSS.bak`). Se conservan los últimos 14.
- **Manual:** `bash deploy/respaldar.sh` (también lo ejecuta `actualizar.sh` antes de cada despliegue).
- **Copia fuera del servidor:** descargar periódicamente un `.bak` a la PC, por ejemplo con `scp` o desde la consola SSH. Además, Lightsail guarda snapshots diarios del disco completo.
- **Restaurar:**

```bash
ls deploy/respaldos
bash deploy/restaurar.sh RanchoVa_20261221_030000.bak
```

El script detiene la API, restaura la base, la vuelve a iniciar y pide confirmación antes de reemplazar nada. Después hay que hacer la prueba de humo. Nunca se debe borrar el volumen `datos-sql` (`docker compose down -v`) sin un respaldo verificado.

### Datos de demostración y reseteo del servidor académico

Con `DATOS_DE_PRUEBA=true` la API carga el catálogo de ejemplo y el usuario `cajero`. Con `DATOS_HISTORIAL_DIAS=60` además genera, si la base no tiene ventas, un historial ficticio coherente: proveedores, ingresos de mercadería, una caja por día con sus ventas y arqueo, mermas, salidas de caja y algunas anulaciones. Así los reportes, el panel y las alertas tienen datos para la demostración.

Para volver la base a cero y regenerar esos datos (por ejemplo, antes de la defensa):

```bash
bash deploy/resetear-demo.sh
```

El script pide escribir `RESETEAR`, hace un respaldo, borra la base, reinicia la API y muestra las contraseñas temporales nuevas del Administrador y del cajero. Nunca debe usarse con datos reales del comercio.

## 12. Rollback

1. Detener la versión con problemas: `docker compose stop api web`.
2. Volver al commit o etiqueta anterior (se ve en `deploy/despliegues.log`): `bash deploy/actualizar.sh <commit-o-etiqueta>`.
3. Restaurar el respaldo solo si la versión nueva aplicó migraciones incompatibles o dañó datos.
4. Verificar contenedores, logs, ingreso y una venta.
5. Documentar la causa y el cambio revertido.

## 13. Diagnóstico de problemas frecuentes

| Síntoma | Causa probable | Verificación / corrección |
|---|---|---|
| El front-end carga pero la API falla | API detenida o proxy mal configurado | `docker compose logs api`, `sudo nginx -t` |
| La API se reinicia sola | Falta una variable o la base no responde | `docker compose logs api`; revisar `JWT_CLAVE` (32+ caracteres) y `SQL_CLAVE` |
| SQL Server no arranca | Poca memoria o contraseña que no cumple la política | `docker compose logs base`; plan de 4 GB y clave compleja |
| Certificado inválido o vencido | DNS incorrecto o renovación fallida | `nslookup`, puerto 443 abierto en Lightsail, `sudo certbot renew` |
| «Demasiados intentos» para todos los usuarios | Nginx no pasa la IP real | Revisar `X-Forwarded-For` en el sitio de Nginx |
| Datos ausentes tras reiniciar | Volumen recreado | No usar `down -v`; restaurar el último respaldo |
| Error al aplicar una migración | Esquema inesperado | No forzar: revisar logs, restaurar respaldo y corregir la migración |

## 14. Seguridad operativa

- Ninguna contraseña productiva, clave JWT ni contraseña de SQL Server va al repositorio, a capturas ni al documento. La única excepción es la cuenta académica temporal del anexo de accesos.
- `deploy/.env` con permisos `600`; SSH restringido y claves rotadas ante cualquier exposición.
- HTTPS obligatorio; la API y SQL Server no quedan expuestos a Internet.
- Respaldos fuera del servidor y prueba periódica de restauración.
- Registro del commit y la fecha de cada despliegue (`deploy/despliegues.log`).
- Al terminar la corrección: cambiar la contraseña de la cuenta académica y poner `DATOS_DE_PRUEBA=false`.

## 15. Criterio de aceptación del despliegue

El despliegue se acepta cuando la aplicación carga por HTTPS con certificado válido, `/api/salud` responde, las migraciones terminan sin errores, SQL Server conserva los datos al reiniciar, el Administrador y el Cajero ingresan con sus permisos, y los flujos de catálogo, ingreso de mercadería, venta, caja y movimientos de stock superan la prueba de humo.

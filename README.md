# RanchoVa!

Sistema de gestión para Verdulería El Rancho. Proyecto Integrador, Analista Programador, Universidad ORT Uruguay.

Estado: **Sprint 3**. Incluye el inicio de sesión con usuario y contraseña propios (CU-01) y el catálogo de productos y categorías (CU-03).

## Estructura

```
RanchoVa/
├── backend/                         API REST en ASP.NET Core (.NET 10)
│   ├── RanchoVa.slnx                solución
│   ├── src/
│   │   ├── RanchoVa.Domain          entidades y reglas de negocio (no depende de nada)
│   │   ├── RanchoVa.Application     servicios de casos de uso, DTOs e interfaces
│   │   ├── RanchoVa.Infrastructure  Entity Framework Core + SQL Server, hash de contraseñas
│   │   └── RanchoVa.Api             controladores, emisión y validación del JWT, autorización por rol
│   └── tests/RanchoVa.Tests         pruebas unitarias (xUnit)
├── frontend/                        React + Vite + Bootstrap
└── docs/manual/videos/              videos cortos del manual de usuario
```

Las capas siguen la arquitectura de la sección 2.8 del documento: el dominio no depende de la presentación ni del acceso a datos (RNF-05).

## Cómo funciona el inicio de sesión (CU-01)

- Cada usuario tiene nombre de usuario, contraseña y rol (`Administrador` o `Cajero`).
- La base **no guarda contraseñas**: guarda un hash PBKDF2-SHA256 con sal aleatoria y 600.000 iteraciones, que no permite recuperar la contraseña.
- Al ingresar, la API verifica la contraseña y entrega un **token de sesión (JWT)** firmado, válido por 8 horas (un turno). El front-end lo envía en cada llamada y la API valida firma, vigencia y que el usuario siga activo.
- Los usuarios nuevos reciben una **contraseña temporal** y en el primer ingreso tienen que elegir la suya (mínimo 8 caracteres y un número).
- Mensaje genérico ante usuario o contraseña incorrectos y límite de 10 intentos por minuto.
- La clave que firma los tokens **no está en el repositorio**: se guarda en la PC con `dotnet user-secrets`.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (versión LTS)
- [Node.js](https://nodejs.org) 20 o superior
- SQL Server: LocalDB (viene con Visual Studio), SQL Server Express o un contenedor Docker
- Git y una cuenta de GitHub

## Paso 1. Back-end

Desde la carpeta `backend`:

```powershell
# Herramienta de Entity Framework (una sola vez por PC)
dotnet tool install --global dotnet-ef

dotnet build
dotnet test
```

Clave para firmar los tokens (una sola vez por PC). En PowerShell, desde `backend\src\RanchoVa.Api`:

```powershell
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:Clave" ([Convert]::ToBase64String($bytes))
```

(En Linux o macOS: `dotnet user-secrets set "Jwt:Clave" "$(openssl rand -base64 64)"`.)

Crear la base de datos (incluye las seis categorías: Frutas, Verduras, Almacén, Bebidas, Mascotas y Naturales). Desde `backend`:

```powershell
dotnet ef migrations add Inicial -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api
dotnet ef database update -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api
```

Si no usás LocalDB, cambiá la cadena de conexión `RanchoVa` en `src/RanchoVa.Api/appsettings.json`.

Ejecutar la API:

```powershell
dotnet run --project src/RanchoVa.Api     # http://localhost:5080
```

**Primer arranque:** si la base no tiene usuarios, la API crea el Administrador de la sección `AdminInicial` de `appsettings.json` y muestra en la consola, una sola vez, su **contraseña temporal** (línea amarilla `warn`). Anotala para el primer ingreso.

**Datos de prueba (solo en desarrollo):** con `"DatosDePrueba": { "Cargar": true }` en `appsettings.Development.json`, al arrancar se cargan 37 productos de ejemplo de las seis categorías (`RanchoVa.Application/DatosDePrueba/CatalogoDePrueba.cs`) y el usuario `cajero` con rol Cajero, cuya contraseña temporal también aparece una sola vez en la consola. No duplica lo que ya existe y nunca se ejecuta en producción. Los productos quedan con stock 0 hasta el primer ingreso de mercadería (CU-05).

## Paso 2. Front-end

En otra terminal, desde la carpeta `frontend`:

```powershell
npm install
npm run dev               # http://localhost:5173
```

No hace falta archivo `.env` si la API corre en `http://localhost:5080`.

## Prueba rápida (casos de prueba del Anexo 5)

| Caso | Qué hacer | Resultado esperado |
|---|---|---|
| CP-39 | Ingresar con `nrepetto` y la contraseña temporal de la consola | Pide elegir una contraseña nueva y luego entra |
| CP-15 | Ingresar con el usuario `cajero` | Ve solo el menú de mostrador |
| CP-16 | Ingresar con una contraseña incorrecta | «Usuario o contraseña incorrectos.» |
| CP-17 | Poner `Activo = 0` al usuario en la tabla `Usuarios` e ingresar | «Tu usuario está desactivado…» |
| CP-18 | Con la sesión abierta, esperar a que venza (o poner `"DuracionMinutos": 1` en appsettings) | Vuelve al ingreso con «Tu sesión venció…» |
| CP-40 | `GET /api/sesion` sin token (archivo `RanchoVa.Api.http`) | 401 |
| CP-23 | Productos → Nuevo producto por kg | Se crea con stock 0 |
| CP-24 | Crear otro producto con el mismo código | «Ya existe un producto con el código…» |
| CP-25 | Desactivar un producto | Desaparece de la lista; con «Mostrar inactivos» vuelve a verse |

## Ramas (plan SCM, sección 2.10.4)

- `main`: siempre estable.
- Una rama por funcionalidad, creada desde `main`: `feature/cu-01-login`, `feature/cu-03-productos`.
- Se integra a `main` con un *pull request* cuando las pruebas pasan.
- Al cerrar cada incremento aprobado se etiqueta una versión (`v1.0`, `v2.0`, `v3.0`).

Repositorio: `https://github.com/NicoR95/ProyectoIntegradorRanchoVa`.

## Próximos pasos

- CU-02 Gestionar usuarios y roles: alta con contraseña temporal, cambio de rol, desactivación y restablecimiento de contraseña.
- Ingreso con Google (OpenID Connect) para las cuentas autorizadas, en un sprint posterior.
- CU-04, CU-05, CU-06, CU-18 y CU-19 para completar el Incremento 1.

## Uso de IA generativa

La estructura inicial del código se generó con asistencia de Claude (Anthropic) y fue revisada y adaptada por el alumno. Se declara en el Anexo 3 del documento del proyecto.

# RanchoVa!

Sistema de gestión para Verdulería El Rancho. Proyecto Integrador, Analista Programador, Universidad ORT Uruguay.

Estado: **Sprint 3**. Incluye el inicio de sesión con Amazon Cognito (CU-01) y el catálogo de productos y categorías (CU-03).

## Estructura

```
RanchoVa/
├── backend/                         API REST en ASP.NET Core (.NET 10)
│   ├── RanchoVa.slnx                solución
│   ├── src/
│   │   ├── RanchoVa.Domain          entidades y reglas de negocio (no depende de nada)
│   │   ├── RanchoVa.Application     servicios de casos de uso, DTOs e interfaces
│   │   ├── RanchoVa.Infrastructure  Entity Framework Core + SQL Server
│   │   └── RanchoVa.Api             controladores, autenticación y autorización por rol
│   └── tests/RanchoVa.Tests         pruebas unitarias (xUnit)
├── frontend/                        React + Vite + Bootstrap + AWS Amplify (Cognito)
└── docs/
    ├── sql/                         alta del primer Administrador
    └── manual/videos/               videos cortos del manual de usuario
```

Las capas siguen la arquitectura de la sección 2.8 del documento: el dominio no depende de la presentación ni del acceso a datos (RNF-05).

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (versión LTS)
- [Node.js](https://nodejs.org) 20 o superior
- SQL Server: LocalDB (viene con Visual Studio), SQL Server Express o un contenedor Docker
- Una cuenta de AWS (Amazon Cognito no tiene costo para menos de 10.000 usuarios activos por mes)
- Git y una cuenta de GitHub

## Paso 1. Configurar Amazon Cognito

En la consola de AWS, servicio **Amazon Cognito**, región **São Paulo (sa-east-1)**:

1. **Crear un grupo de usuarios** (*user pool*):
   - Tipo de aplicación: **aplicación de una sola página (SPA)**. Así el cliente se crea **sin secreto**, que es lo que necesita el front-end.
   - Opción de inicio de sesión: **nombre de usuario**.
   - **Desactivar el registro abierto** (*self-registration*): solo el Administrador crea usuarios.
   - No marcar atributos obligatorios.
2. **Política de contraseñas**: mínimo 8 caracteres y que exija números. Destildar mayúsculas, minúsculas y símbolos, para que coincida con la pantalla «Elegí tu contraseña».
3. **Cliente de la aplicación** (*app client*): verificar que tenga habilitados `ALLOW_USER_SRP_AUTH` y `ALLOW_REFRESH_TOKEN_AUTH`.
4. **Grupos**: crear dos grupos con estos nombres exactos: `Administrador` y `Cajero`.
5. **Primer usuario**: crear un usuario (por ejemplo `nrepetto`) con una contraseña temporal y agregarlo al grupo `Administrador`. Copiar su **sub** (identificador del usuario).
6. Anotar el **ID del grupo de usuarios** (`sa-east-1_XXXXXXXXX`) y el **ID del cliente**.

## Paso 2. Back-end

```bash
cd backend

# Herramienta de Entity Framework (una sola vez)
dotnet tool install --global dotnet-ef

dotnet restore
```

En `src/RanchoVa.Api/appsettings.json` completar la sección `Cognito` (`UserPoolId` y `ClientId`) y, si no usás LocalDB, la cadena de conexión `RanchoVa`.

Crear la base de datos (incluye las seis categorías: Frutas, Verduras, Almacén, Bebidas, Mascotas y Naturales):

```bash
dotnet ef migrations add Inicial -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api
dotnet ef database update -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api
```

Dar de alta el primer Administrador: abrir `docs/sql/usuario-admin-inicial.sql`, pegar el **sub** copiado en Cognito y ejecutarlo (SQL Server Management Studio, Azure Data Studio o el Explorador de SQL Server de Visual Studio).

Ejecutar la API y las pruebas:

```bash
dotnet run --project src/RanchoVa.Api     # http://localhost:5080
dotnet test                               # pruebas unitarias
```

## Paso 3. Front-end

```bash
cd frontend
cp .env.example .env      # en Windows: copy .env.example .env
```

Completar `.env` con el ID del grupo de usuarios y el ID del cliente de Cognito. Luego:

```bash
npm install
npm run dev               # http://localhost:5173
```

## Prueba rápida (casos de prueba del Anexo 5)

| Caso | Qué hacer | Resultado esperado |
|---|---|---|
| CP-39 | Ingresar con el usuario recién creado y su contraseña temporal | Pide elegir una contraseña nueva y luego entra |
| CP-15 | Ingresar con un usuario del grupo Cajero | Ve solo el menú de mostrador |
| CP-16 | Ingresar con una contraseña incorrecta | «Usuario o contraseña incorrectos.» |
| CP-17 | Poner `Activo = 0` al usuario en la tabla `Usuarios` e ingresar | Acceso rechazado |
| CP-40 | `GET /api/sesion` sin token (archivo `RanchoVa.Api.http`) | 401 |
| CP-23 | Productos → Nuevo producto por kg | Se crea con stock 0 |
| CP-24 | Crear otro producto con el mismo código | «Ya existe un producto con el código…» |
| CP-25 | Desactivar un producto | Desaparece de la lista; con «Mostrar inactivos» vuelve a verse |

## Ramas (plan SCM, sección 2.10.4)

- `main`: siempre estable.
- Una rama por funcionalidad, creada desde `main`: `feature/cu-01-login`, `feature/cu-03-productos`.
- Se integra a `main` con un *pull request* cuando las pruebas pasan.
- Al cerrar cada incremento aprobado se etiqueta una versión (`v1.0`, `v2.0`, `v3.0`).

Primer envío al repositorio:

```bash
git init
git add .
git commit -m "Sprint 3: estructura de la solución, login con Cognito y catálogo"
git branch -M main
git remote add origin https://github.com/USUARIO/RanchoVa.git
git push -u origin main
```

## Próximos pasos

- CU-02 Gestionar usuarios y roles (alta desde la aplicación con el SDK de AWS).
- CU-04, CU-05, CU-06, CU-18 y CU-19 para completar el Incremento 1.

## Uso de IA generativa

La estructura inicial del código se generó con asistencia de Claude (Anthropic) y fue revisada y adaptada por el alumno. Se declara en el Anexo 3 del documento del proyecto.

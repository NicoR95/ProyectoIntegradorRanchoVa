# RanchoVa! — contexto para Claude Code

Sistema de gestión para Verdulería El Rancho (Canelones, Uruguay). Proyecto Integrador de Analista Programador, Universidad ORT Uruguay. Alumno: Nicolás Repetto. Tutor: Rafael Cohen.

## Idioma y estilo
- Responder y comentar el código en **español rioplatense**.
- Nombres del dominio en español (`Producto`, `Categoria`, `StockMinimo`); nombres técnicos del framework en inglés.
- Explicar los cambios antes de hacerlos: el alumno tiene que entender y defender el código.

## Stack
- Back-end: ASP.NET Core Web API, **.NET 10**, Entity Framework Core 10, SQL Server.
- Front-end: React + Vite + Bootstrap 5 (JavaScript, sin TypeScript).
- Autenticación: **propia**. Usuario y contraseña en la tabla `Usuarios` (solo el hash PBKDF2-SHA256, nunca la contraseña); la API emite un JWT (HMAC-SHA256, 8 h) con `sub`, `usuario` y `rol`, y lo valida en cada llamada. Roles `Administrador` y `Cajero`. La clave de firma va en `dotnet user-secrets` (`Jwt:Clave`), nunca en el repositorio. Contraseña temporal + cambio obligatorio en el primer ingreso. Ingreso con Google: previsto para un sprint posterior.

## Arquitectura (no romper la separación en capas, RNF-05)
- `RanchoVa.Domain`: entidades y reglas de negocio; no depende de nada.
- `RanchoVa.Application`: servicios por caso de uso, DTOs e interfaces de repositorio.
- `RanchoVa.Infrastructure`: EF Core, configuraciones, repositorios, migraciones.
- `RanchoVa.Api`: controladores, autenticación, autorización por rol (políticas `Cajero` y `Administrador`) y manejo de errores (ProblemDetails).
- Las reglas de negocio lanzan `ReglaNegocioException` (400); `NoEncontradoException` (404); `ConflictoException` (409); `CredencialesInvalidasException` (401); `AccesoDenegadoException` (403).
- La autorización se aplica **en el servidor**, no solo ocultando opciones en la interfaz (RNF-01).

## Reglas de negocio clave
- RN-01: se puede vender sin stock suficiente; queda negativo y marcado para revisión.
- RN-02: costo de referencia = costo unitario del último ingreso.
- RN-03: margen % = (precio − costo) / precio × 100.
- RN-04: cada línea de venta guarda precio y costo vigentes.
- RN-07: una sola caja abierta; ventas y salidas requieren caja abierta.
- RN-09: merma (Cajero o Administrador) y ajuste (solo Administrador), ambos con motivo.
- RN-11: usuarios se desactivan, no se borran; no dejar el sistema sin Administrador activo.
- RN-12: kg con hasta 3 decimales, unidades enteras; producto inactivo no aparece en venta.
- Una venta actualiza venta, stock y caja en **una sola transacción** (RNF-07).

## Catálogo
Seis categorías: Frutas, Verduras, Almacén, Bebidas, Mascotas (raciones, sueltas por kg o en bolsa por unidad) y Naturales (frutos secos, mantequilla de maní, miel).

## Casos de uso y estado
- Incremento 1: CU-01 Iniciar sesión, CU-02 Usuarios, CU-03 Productos y categorías, CU-04 Proveedores, CU-05 Ingreso de mercadería, CU-06 Merma, CU-18 Ajuste, CU-19 Movimientos.
- Incremento 2: CU-07 a CU-12 (venta, anulación, caja, alertas). Incremento 3: CU-13 a CU-17 (clientes, costos, reportes).
- **Sprint 3 (en curso): CU-01 y CU-03.** Casos de prueba CP-15 a CP-40 (Anexo 5 del documento).

## Comandos
```bash
# back-end (desde backend/)
dotnet build
dotnet test
dotnet run --project src/RanchoVa.Api
dotnet ef migrations add <Nombre> -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api
dotnet ef database update -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api

# front-end (desde frontend/)
npm install
npm run dev
```

## Git
- `main` siempre estable; ramas `feature/cu-XX-descripcion`; integrar con pull request cuando pasan las pruebas.
- Mensajes de commit en español, indicando el caso de uso.

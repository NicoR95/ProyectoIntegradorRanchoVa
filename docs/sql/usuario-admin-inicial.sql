-- Alta del primer Administrador en la base de RanchoVa!.
-- Ejecutar UNA vez, después de aplicar la migración inicial (dotnet ef database update).
--
-- 1. Creá el usuario en la consola de Amazon Cognito y agregalo al grupo "Administrador".
-- 2. Copiá su "sub" (en la consola figura como "User ID" o "sub") y pegalo abajo.
-- 3. Los siguientes usuarios se van a crear desde la pantalla de Usuarios (CU-02, próximo sprint).

USE RanchoVa;
GO

INSERT INTO Usuarios (CognitoSub, NombreUsuario, NombreCompleto, Rol, Activo, FechaAlta)
VALUES ('PEGAR-AQUI-EL-SUB-DE-COGNITO', 'nrepetto', 'Nicolás Repetto', 'Administrador', 1, SYSUTCDATETIME());
GO

-- Para probar el rol Cajero, repetí los pasos con un usuario del grupo "Cajero":
-- INSERT INTO Usuarios (CognitoSub, NombreUsuario, NombreCompleto, Rol, Activo, FechaAlta)
-- VALUES ('PEGAR-SUB', 'cajero1', 'Cajero de prueba', 'Cajero', 1, SYSUTCDATETIME());

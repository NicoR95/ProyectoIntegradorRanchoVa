@echo off
rem Compila, corre las pruebas y genera la migracion de CU-08/CU-10. Deja todo en revision.log
cd /d "%~dp0"
set LOG=%~dp0revision.log
echo ==== %date% %time% ==== > "%LOG%"
echo ==== BUILD ==== >> "%LOG%"
dotnet build --nologo -v q >> "%LOG%" 2>&1
if errorlevel 1 (echo BUILD FALLO >> "%LOG%" & goto fin)
echo ==== TEST ==== >> "%LOG%"
dotnet test --nologo --no-build -v q >> "%LOG%" 2>&1
if errorlevel 1 (echo TEST FALLO >> "%LOG%" & goto fin)
echo ==== MIGRACION ==== >> "%LOG%"
if not exist "src\RanchoVa.Infrastructure\Migrations\*_Sprint6AnulacionSalidas.cs" (
  dotnet ef migrations add Sprint6AnulacionSalidas -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api >> "%LOG%" 2>&1
)
echo ==== SQL ==== >> "%LOG%"
dotnet ef migrations script Sprint6Descuentos Sprint6AnulacionSalidas -p src/RanchoVa.Infrastructure -s src/RanchoVa.Api >> "%LOG%" 2>&1
:fin
echo ==== FIN ==== >> "%LOG%"

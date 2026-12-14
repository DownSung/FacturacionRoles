@echo off
setlocal
cd /d "%~dp0"
dotnet build FacturacionRoles.sln -c Release
if errorlevel 1 (
  echo Comprueba que el SDK de .NET este instalado.
  pause
  exit /b 1
)
"%~dp0tests\Facturacion.Pruebas\bin\Release\net48\Facturacion.Pruebas.exe" --ui
set "resultado=%errorlevel%"
pause
exit /b %resultado%

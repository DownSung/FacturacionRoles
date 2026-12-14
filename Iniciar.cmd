@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Instala el SDK de .NET o abre FacturacionRoles.sln en Visual Studio.
  pause
  exit /b 1
)
dotnet build FacturacionRoles.sln -c Release
if errorlevel 1 (
  echo Revisa los mensajes de compilacion y la conexion a NuGet.
  pause
  exit /b 1
)
start "" "%~dp0src\Facturacion.WinForms\bin\Release\net48\Facturacion.exe"

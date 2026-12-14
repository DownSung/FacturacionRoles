# Configuración de la práctica

## Relación con el sistema de facturación

Se adaptó el esquema de `bd_facturacion`. Se conservan los campos de clientes, los productos asociados a categorías y las referencias de facturas y detalle de factura que impiden eliminar un registro en uso. La tabla de usuarios tiene una clave externa a roles y una columna de hash. Los nombres, identificaciones y contactos son ficticios.

El alcance de esta entrega comprende los dos catálogos, el inicio de sesión, el menú y el registro de accesos. La emisión de facturas y los disparadores de ventas pertenecen al módulo de facturación original.

## Configurar MariaDB de forma opcional

1. Inicia MariaDB. Importa [MariaDB.sql](../sql/MariaDB.sql) una sola vez desde phpMyAdmin o un cliente SQL. Se crea la base **facturacion_roles**. Si ya existe, detente y revisa qué instalación quieres utilizar. Conserva la base original del grupo.
2. Usa una cuenta del servidor con permiso de lectura en usuarios, roles y categorías, y permisos de lectura, inserción, actualización y eliminación en clientes y productos. La cuenta del servidor es independiente de las tres cuentas de la aplicación.
3. Abre PowerShell en la carpeta que contiene la solución. El siguiente ejemplo solicita las credenciales del servidor y conserva la conexión solo durante la sesión de ejecución.

```powershell
$credencial = Get-Credential -Message "Cuenta local de MariaDB"
$conexion = New-Object System.Data.Common.DbConnectionStringBuilder
$conexion["Server"] = "127.0.0.1"
$conexion["Port"] = 3306
$conexion["Database"] = "facturacion_roles"
$conexion["User ID"] = $credencial.UserName
$conexion["Password"] = $credencial.GetNetworkCredential().Password
try {
    dotnet build FacturacionRoles.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw "Revisa la compilación." }
    $env:FACTURACION_MARIADB = $conexion.ConnectionString
    Start-Process ".\src\Facturacion.WinForms\bin\Release\net48\Facturacion.exe" -Wait
} finally {
    Remove-Item Env:FACTURACION_MARIADB -ErrorAction SilentlyContinue
    $conexion.Clear()
    Remove-Variable credencial,conexion -ErrorAction SilentlyContinue
}
```

Sin la variable `FACTURACION_MARIADB`, el programa usa SQLite. Los cambios de cada motor se conservan por separado. No se copian registros de una base a la otra.

## Auditoría y límites de la demostración

El archivo de auditoría local funciona desde el primer inicio. Para registrar también los accesos denegados en **Visor de eventos → Registros de Windows → Aplicación**, un administrador puede ejecutar [RegistrarEventos.ps1](RegistrarEventos.ps1) una sola vez desde Windows PowerShell. El origen se llama `FacturacionRoles` y el evento lleva el identificador 1001. El programa funciona sin privilegios elevados.

Esta es una práctica de escritorio. Quien tenga permisos de escritura sobre el archivo SQLite o el log local puede alterarlos fuera de la aplicación. En un sistema compartido, la autorización debe validarse también en un servidor, con cuentas propias, permisos mínimos y registros protegidos. No uses las cuentas de demostración en producción.

## Compilar y probar en Windows

Desde la raíz del proyecto, con el SDK de .NET instalado y acceso a NuGet, ejecuta en PowerShell los comandos siguientes.

```powershell
dotnet restore FacturacionRoles.sln --locked-mode
dotnet build FacturacionRoles.sln -c Release --no-restore
.\tests\Facturacion.Pruebas\bin\Release\net48\Facturacion.Pruebas.exe --ui
```

Las pruebas normales crean una base SQLite temporal y la borran al terminar. Con `--ui` se abren formularios durante unos segundos. Si ejecutas la aplicación de pruebas sin argumentos se omiten las comprobaciones que requieren escritorio.

Para probar MariaDB usa **solo una base de ensayo recién creada con el script**. Las pruebas realizan cambios reales, verifican las restricciones sobre los registros de ejemplo y eliminan los datos de prueba al finalizar correctamente. En el bloque de PowerShell de MariaDB, sustituye la asignación de la variable y la línea de inicio por estas dos líneas, y limpia `FACTURACION_PRUEBA_MARIADB` en el bloque `finally`.

```powershell
$env:FACTURACION_PRUEBA_MARIADB = $conexion.ConnectionString
.\tests\Facturacion.Pruebas\bin\Release\net48\Facturacion.Pruebas.exe --mariadb --ui
```

# Personalización dinámica del menú principal según roles de usuario en WinForms

Módulo del sistema de facturación en C# y .NET Framework 4.8. Las pantallas de **Clientes** y **Productos** permiten crear, consultar, modificar y eliminar registros. Al iniciar sesión, el sistema lee el rol de la base y ajusta el menú, las acciones de los formularios y los atajos de teclado.

## Ejecutar en Windows

1. Abre `FacturacionRoles.sln` en Visual Studio 2022 o posterior con la carga de trabajo **Desarrollo de escritorio de .NET** y el paquete de destino de .NET Framework 4.8.
2. Selecciona **Facturacion.WinForms** como proyecto de inicio, permite la restauración de NuGet y pulsa **F5**. Si ya tienes el SDK de .NET, también puedes abrir `Iniciar.cmd` desde la carpeta del proyecto.
3. Entra con una de las cuentas de prueba. Pulsa **Cerrar sesión** para cambiar de usuario.

El primer inicio crea el archivo local `%LOCALAPPDATA%\FacturacionRoles\facturacion.sqlite` con [SQLite.sql](sql/SQLite.sql). No hace falta instalar un servidor. Si usas XAMPP o MariaDB, consulta la [configuración alternativa](docs/Configuracion.md).

## Cuentas ficticias de demostración

| Usuario | Contraseña | Rol | Clientes | Productos | Auditoría |
|---|---|---|---|---|---|
| `admin` | `Admin2026!` | Admin | CRUD completo | CRUD completo | Sí |
| `operador` | `Opera2026!` | Operador | Consultar, crear y editar | Consultar | No |
| `consulta` | `Lee2026!` | Consulta | Consultar | Consultar | No |

Las claves son públicas y exclusivas de esta práctica. Se almacenan como hashes bcrypt en la base. El sistema usa parámetros SQL y protege los registros referenciados por una factura. Para ensayar la eliminación, crea un registro nuevo y bórralo como Admin.

## Comprobar los permisos

- **Operador** puede registrar clientes. Pulsa **Alt+A** para comprobar la denegación de acceso a Auditoría.
- **Consulta** puede abrir Productos con **Alt+P**. Pulsa **Ctrl+E** y observa el mensaje de acceso denegado.
- **Admin** puede modificar el inventario y ver ambos intentos en **Auditoría → Ver accesos**. El archivo `%LOCALAPPDATA%\FacturacionRoles\accesos.log` registra fecha, evento, ID, rol y acción.

[Ver las capturas de pantalla](evidencias/)

### Menú según el rol

| Admin | Operador | Consulta |
|---|---|---|
| [![Admin](evidencias/01-admin.png)](evidencias/01-admin.png) | [![Operador](evidencias/02-operador.png)](evidencias/02-operador.png) | [![Consulta](evidencias/03-consulta.png)](evidencias/03-consulta.png) |

[Acceso denegado](evidencias/05-denegado.png) · [Historial de accesos](evidencias/09-auditoria.png)

## Navegación y estructura

**Tab** y **Mayús+Tab** recorren las acciones disponibles. **Enter** confirma y **Esc** vuelve desde un formulario. En el menú, **Alt+C** abre Clientes, **Alt+P** abre Productos y **Alt+S** cierra la sesión. En los catálogos, **Ctrl+B** enfoca el buscador, **F5** actualiza, **Ctrl+N** crea, **Ctrl+E** edita y **Supr** elimina con confirmación cuando la tabla tiene el foco.

| Capa | Responsabilidad |
|---|---|
| [Core](src/Facturacion.Core) | Valida credenciales y datos. [Autorizacion.cs](src/Facturacion.Core/Autorizacion.cs) define la matriz única de permisos y verifica cada operación. |
| [Datos](src/Facturacion.Datos) | Implementa los repositorios SQL con ADO.NET y mantiene la bitácora. |
| [WinForms](src/Facturacion.WinForms) | Recibe los servicios por constructor. [FiltroControles.cs](src/Facturacion.WinForms/FiltroControles.cs) recorre los controles anidados y aplica los roles de `Tag`. |
| [Pruebas](tests/Facturacion.Pruebas) | Verifica el acceso, las restricciones y los CRUD. Ejecuta `Probar.cmd` en Windows para incluir las pantallas. |

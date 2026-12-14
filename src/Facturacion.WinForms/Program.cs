using System;
using System.IO;
using System.Windows.Forms;
using Facturacion.Core;
using Facturacion.Datos;

namespace Facturacion.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            string ruta = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "FacturacionRoles");
            var log = new Bitacora(ruta);
            string? servidor = Environment.GetEnvironmentVariable("FACTURACION_MARIADB");
            var db = string.IsNullOrWhiteSpace(servidor)
                ? BaseDatos.Local(Path.Combine(ruta, "facturacion.sqlite"))
                : BaseDatos.MariaDB(servidor!);

            // Aquí se conectan las capas. Los formularios reciben únicamente servicios.
            var auth = new Autenticacion(new UsuariosSql(db), log);
            var clientes = new ClientesSql(db);
            var productos = new ProductosSql(db);
            while (true)
            {
                using var login = new FrmIngreso(auth);
                if (login.ShowDialog() != DialogResult.OK || login.Sesion == null) break;
                var acceso = new Autorizacion(login.Sesion, log);
                using var menu = new FrmPrincipal(acceso, new Clientes(clientes, acceso),
                    new Productos(productos, acceso));
                DialogResult resultado;
                try { resultado = menu.ShowDialog(); }
                finally { acceso.Cerrar(); }
                if (resultado != DialogResult.Retry) break;
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(Tema.Mensaje(error), "Facturación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

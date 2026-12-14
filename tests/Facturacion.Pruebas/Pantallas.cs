using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Facturacion.Core;
using Facturacion.Datos;
using Facturacion.WinForms;

namespace Facturacion.Pruebas;

internal static partial class Program
{
    static partial void ProbarPantallas(string[] args, ClientesSql clientes, ProductosSql productos,
        Autorizacion admin, Autorizacion operador, Autorizacion consulta)
    {
        if (!args.Contains("--ui")) return;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        foreach (var acceso in new[] { admin, operador, consulta })
        {
            var sc = new Clientes(clientes, acceso);
            var sp = new Productos(productos, acceso);
            string rol = acceso.Sesion.Rol.ToString();
            bool total = acceso == admin;
            bool escribir = acceso != consulta;
            using (var menu = new FrmPrincipal(acceso, sc, sp))
            {
                menu.Show();
                Application.DoEvents();
                Verificar(Boton(menu, "verClientes", true) && Boton(menu, "verProductos", true) &&
                    Boton(menu, "nuevoCliente", escribir) && Boton(menu, "nuevoProducto", total) &&
                    Boton(menu, "verAuditoria", total) && Campo(menu, "nuevoCliente").Visible == escribir &&
                    Campo(menu, "nuevoProducto").Visible == total, "Menú y tabulación de " + rol);
                menu.Close();
            }
            using (var vista = new FrmClientes(sc))
            {
                ProbarListado(vista, rol + " en Clientes", escribir, total);
            }
            using (var vista = new FrmProductos(sp))
            {
                ProbarListado(vista, rol + " en Productos", total, total);
            }
        }

        var servicioC = new Clientes(clientes, admin);
        var servicioP = new Productos(productos, admin);
        using (var formulario = new FrmCliente(servicioC))
        {
            formulario.Show();
            Application.DoEvents();
            Campo(formulario, "nombre").Text = "Cliente de prueba";
            Campo(formulario, "cedula").Text = "1800000919";
            PulsarGuardar(formulario);
        }
        var cliente = servicioC.Listar().Single(c => c.Cedula == "1800000919");
        Verificar(cliente.Nombre == "Cliente de prueba", "Alta desde el formulario de cliente");
        using (var editar = new FrmCliente(servicioC, cliente))
        {
            editar.Show();
            Application.DoEvents();
            Campo(editar, "nombre").Text = "Cliente actualizado";
            PulsarGuardar(editar);
        }
        Verificar(servicioC.Listar().Single(c => c.Id == cliente.Id).Nombre == "Cliente actualizado",
            "Edición desde el formulario de cliente");
        servicioC.Borrar(cliente.Id);

        using (var formulario = new FrmProducto(servicioP))
        {
            formulario.Show();
            Application.DoEvents();
            Campo(formulario, "nombre").Text = "Producto de prueba";
            Campo(formulario, "codigo").Text = "UI-DEMO";
            ((ComboBox)Campo(formulario, "categoria")).SelectedValue = 2;
            ((NumericUpDown)Campo(formulario, "precio")).Value = 14.65m;
            PulsarGuardar(formulario);
        }
        var producto = servicioP.Listar().Single(p => p.Codigo == "UI-DEMO");
        Verificar(producto.IdCategoria == 2 && producto.Precio == 14.65m, "Alta desde el formulario de producto");
        using (var editar = new FrmProducto(servicioP, producto))
        {
            editar.Show();
            Application.DoEvents();
            ((NumericUpDown)Campo(editar, "stock")).Value = 12;
            PulsarGuardar(editar);
        }
        var actualizado = servicioP.Listar().Single(p => p.Id == producto.Id);
        Verificar(actualizado.Stock == 12 && actualizado.IdCategoria == 2, "Edición desde el formulario de producto");
        servicioP.Borrar(producto.Id);

        Esperar<UnauthorizedAccessException>(() => new FrmProducto(new Productos(productos, operador)),
            "Sin acceso directo al editor de productos como Operador");
        Esperar<UnauthorizedAccessException>(() => new FrmCliente(new Clientes(clientes, consulta)),
            "Sin acceso directo al editor de clientes como Consulta");
        Esperar<UnauthorizedAccessException>(() => new FrmAuditoria(consulta),
            "Sin acceso directo a la auditoría como Consulta");
    }

    private static Control Campo(Form f, string nombre) => f.Controls.Find(nombre, true).Single();

    private static bool Boton(Form f, string nombre, bool habilitado)
    {
        var boton = (Button)Campo(f, nombre);
        return boton.Tag is string roles && roles.Length != 0 && boton.Enabled == habilitado &&
            boton.TabStop == habilitado && boton.AccessibleName?.Length > 0;
    }

    private static void ProbarListado(Form vista, string nombre, bool escribir, bool eliminar)
    {
        vista.Show();
        var tabla = (DataGridView)Campo(vista, "tabla");
        EsperarInterfaz(() => tabla.Rows.Count > 0 && Campo(vista, "actualizar").Enabled);
        Verificar(tabla.ReadOnly && Boton(vista, "nuevo", escribir) && Boton(vista, "editar", escribir) &&
            Boton(vista, "eliminar", eliminar), "Acciones de " + nombre);
        Campo(vista, "buscar").Text = "ZZZ-SIN-COINCIDENCIAS";
        Application.DoEvents();
        Verificar(tabla.Rows.Count == 0 && !Campo(vista, "editar").Enabled &&
            !Campo(vista, "eliminar").Enabled, "Búsqueda sin resultados de " + nombre);
        vista.Close();
    }

    private static void PulsarGuardar(Form vista)
    {
        ((Button)Campo(vista, "guardar")).PerformClick();
        EsperarInterfaz(() => vista.DialogResult == DialogResult.OK || Campo(vista, "aviso").Text.Length > 0);
        if (vista.DialogResult != DialogResult.OK) throw new Exception(Campo(vista, "aviso").Text);
        vista.Close();
    }

    private static void EsperarInterfaz(Func<bool> lista)
    {
        var reloj = Stopwatch.StartNew();
        while (!lista())
        {
            if (reloj.Elapsed.TotalSeconds > 12) throw new TimeoutException("El formulario tardó demasiado.");
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }
}

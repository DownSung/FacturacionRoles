using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

public abstract class FrmCatalogo<T> : Form where T : Registro
{
    private readonly Catalogo<T> servicio;
    private readonly Label estado;
    private readonly TextBox buscar;
    private readonly Button editar, eliminar, nuevo, actualizar;
    protected readonly DataGridView Tabla;
    private List<T> datos = new();
    private bool ocupado;
    private T? Seleccion => Tabla.CurrentRow?.DataBoundItem as T;

    protected FrmCatalogo(Catalogo<T> servicio, string titulo, string filtro)
    {
        this.servicio = servicio;
        servicio.Acceso.Exigir(servicio.Ver);
        Tema.Ventana(this, titulo, 1060, 590);
        Tema.TextoEn(this, titulo, 28, 16, 485, 50, 21, true);
        var sesion = servicio.Acceso.Sesion;
        bool soloLectura = !servicio.Acceso.Permite(servicio.Editar);
        Tema.Insignia(this, sesion.Rol + (soloLectura ? "   /   Solo lectura" : "   /   Edición"),
            793, 25, 235, soloLectura ? Tema.Hielo : Tema.Menta, soloLectura ? Tema.Azul : Tema.Acento);
        Tema.TextoEn(this, filtro, 30, 73, 470, 24, 10, true, Tema.Texto);
        buscar = Tema.Caja(this, "buscar", filtro, 32, 104, 331, 100, 0);
        buscar.TextChanged += (_, _) => Filtrar();
        actualizar = Tema.Boton(this, "actualizar", "Actualizar (F5)", 378, 98, 151, 39, 1);
        actualizar.Tag = servicio.Acceso.Etiqueta(servicio.Ver);
        actualizar.Click += async (_, _) => await Recargar();
        nuevo = Tema.Boton(this, "nuevo", "+  &Nuevo", 603, 98, 135, 39, 2, true);
        editar = Tema.Boton(this, "editar", "&Editar", 748, 98, 133, 39, 3);
        eliminar = Tema.Boton(this, "eliminar", "E&liminar", 891, 98, 137, 39, 4);
        eliminar.ForeColor = Tema.Alerta;
        nuevo.Tag = servicio.Acceso.Etiqueta(servicio.Crear);
        editar.Tag = servicio.Acceso.Etiqueta(servicio.Editar);
        eliminar.Tag = servicio.Acceso.Etiqueta(servicio.Eliminar);
        nuevo.Click += async (_, _) => await AbrirEditor(true);
        editar.Click += async (_, _) => await AbrirEditor(false);
        eliminar.Click += async (_, _) => await Eliminar();
        Tabla = Tablas.Crear(this, new Rectangle(32, 159, 996, 323), titulo);
        Tabla.TabIndex = 5;
        Tabla.SelectionChanged += (_, _) => AjustarBotones();
        Tabla.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await AbrirEditor(false); };
        estado = Tema.TextoEn(this, "", 30, 493, 829, 34, 10.5f, true, Tema.Acento);
        estado.Name = "estado";
        estado.AccessibleRole = AccessibleRole.StatusBar;
        Tema.TextoEn(this, "Ctrl+B  Buscar       Ctrl+N  Nuevo       Ctrl+E  Editar       Supr  Eliminar fila       Esc  Volver",
            30, 531, 803, 29, 10, false, Tema.Texto);
        var volver = Tema.Boton(this, "volver", "&Volver", 896, 510, 132, 42, 6);
        volver.DialogResult = DialogResult.Cancel;
        CancelButton = volver;
        Load += (_, _) => FiltroControles.Aplicar(this, servicio.Acceso);
        Shown += async (_, _) => { buscar.Focus(); await Recargar(); };
        FormClosing += (_, e) => e.Cancel = ocupado;
    }

    protected abstract Form Editor(T? registro);
    protected abstract string TextoBusqueda(T registro);

    private void AjustarBotones()
    {
        bool seleccionado = !ocupado && Seleccion != null;
        nuevo.Enabled = !ocupado && servicio.Acceso.Permite(servicio.Crear);
        editar.Enabled = seleccionado && servicio.Acceso.Permite(servicio.Editar);
        eliminar.Enabled = seleccionado && servicio.Acceso.Permite(servicio.Eliminar);
        actualizar.Enabled = !ocupado && servicio.Acceso.Permite(servicio.Ver);
    }

    private void Filtrar(string mensaje = "")
    {
        string filtro = buscar.Text.Trim();
        var filas = datos.Where(x => TextoBusqueda(x).IndexOf(filtro,
            StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
        Tabla.DataSource = filas;
        AjustarBotones();
        estado.ForeColor = Tema.Acento;
        estado.Text = mensaje + (filas.Count == 0 ? "Sin coincidencias." :
            $"{filas.Count} de {datos.Count} registros");
    }

    private void Error(Exception e)
    {
        estado.ForeColor = Tema.Alerta;
        estado.Text = e is UnauthorizedAccessException
            ? "Acceso denegado. Tu rol no permite esta acción. El intento quedó registrado."
            : Tema.Mensaje(e);
    }

    private async Task Recargar(string mensaje = "")
    {
        if (ocupado) return;
        ocupado = true;
        AjustarBotones();
        estado.Text = "Actualizando…";
        try
        {
            datos = await Task.Run(servicio.Listar);
            Filtrar(mensaje);
        }
        catch (Exception e) { Error(e); }
        finally { ocupado = false; AjustarBotones(); }
    }

    private async Task AbrirEditor(bool esNuevo)
    {
        if (ocupado) return;
        try
        {
            servicio.Acceso.Exigir(esNuevo ? servicio.Crear : servicio.Editar);
            if (!esNuevo && Seleccion == null) throw new ReglaException("Selecciona una fila para editar.");
            using var editor = Editor(esNuevo ? null : Seleccion);
            if (editor.ShowDialog(this) != DialogResult.OK) return;
            buscar.Clear();
            await Recargar("Registro guardado.   ");
        }
        catch (Exception e) { Error(e); }
    }

    private async Task Eliminar()
    {
        if (ocupado) return;
        try
        {
            servicio.Acceso.Exigir(servicio.Eliminar);
            var registro = Seleccion ?? throw new ReglaException("Selecciona una fila para eliminar.");
            if (MessageBox.Show(this, $"¿Eliminar el registro «{registro.Nombre}»?",
                "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            ocupado = true;
            AjustarBotones();
            try { await Task.Run(() => servicio.Borrar(registro.Id)); }
            finally { ocupado = false; AjustarBotones(); }
            await Recargar("Registro eliminado.   ");
        }
        catch (Exception e) { Error(e); }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (!ocupado) DialogResult = DialogResult.Cancel;
            return true;
        }
        if (keyData == (Keys.Control | Keys.B)) { buscar.Focus(); buscar.SelectAll(); return true; }
        if (keyData == Keys.F5) { _ = Recargar(); return true; }
        if (keyData == (Keys.Control | Keys.N)) { _ = AbrirEditor(true); return true; }
        if (keyData == (Keys.Control | Keys.E) || (Tabla.Focused && keyData == Keys.Enter))
            { _ = AbrirEditor(false); return true; }
        if (Tabla.Focused && keyData == Keys.Delete) { _ = Eliminar(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

public sealed class FrmClientes : FrmCatalogo<Cliente>
{
    private readonly Clientes clientes;
    public FrmClientes(Clientes clientes) : base(clientes, "Clientes", "Buscar por nombre, cédula, teléfono o correo")
    {
        this.clientes = clientes;
        Tablas.Columna(Tabla, "Cédula / RUC", "Cedula", 152);
        Tablas.Columna(Tabla, "Nombre", "Nombre", 234);
        Tablas.Columna(Tabla, "Teléfono", "Telefono", 142);
        Tablas.Columna(Tabla, "Dirección", "Direccion", 182);
        Tablas.Columna(Tabla, "Correo", "Correo", 248);
    }
    protected override Form Editor(Cliente? registro) => new FrmCliente(clientes, registro);
    protected override string TextoBusqueda(Cliente c) => $"{c.Nombre} {c.Cedula} {c.Telefono} {c.Correo}";
}

public sealed class FrmProductos : FrmCatalogo<Producto>
{
    private readonly Productos productos;
    public FrmProductos(Productos productos) : base(productos, "Productos", "Buscar por código, nombre o categoría")
    {
        this.productos = productos;
        Tablas.Columna(Tabla, "Código", "Codigo", 115);
        Tablas.Columna(Tabla, "Producto", "Nombre", 214);
        Tablas.Columna(Tabla, "Categoría", "Categoria", 184);
        Tablas.Columna(Tabla, "Precio (USD)", "Precio", 128, "N2");
        Tablas.Columna(Tabla, "Stock", "Stock", 81);
        Tablas.Columna(Tabla, "Descripción", "Descripcion", 251);
    }
    protected override Form Editor(Producto? registro) => new FrmProducto(productos, registro);
    protected override string TextoBusqueda(Producto p) => $"{p.Codigo} {p.Nombre} {p.Categoria}";
}

using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

public abstract class FrmEditor<T> : Form where T : Registro
{
    private readonly Catalogo<T> servicio;
    private readonly Button guardar;
    private readonly Label aviso;
    private bool guardando;
    protected int Id { get; }

    protected FrmEditor(Catalogo<T> servicio, int id, string titulo)
    {
        this.servicio = servicio;
        Id = id;
        Permiso permiso = id == 0 ? servicio.Crear : servicio.Editar;
        servicio.Acceso.Exigir(permiso);
        Tema.Ventana(this, titulo, 566, 528);
        BackColor = Tema.Blanco;
        Tema.TextoEn(this, titulo, 31, 19, 498, 42, 19, true);
        Tema.TextoEn(this, "Los campos con asterisco son obligatorios.", 32, 66, 498, 26, 10, false, Tema.Texto);
        aviso = Tema.TextoEn(this, "", 32, 395, 500, 46, 10.2f, true, Tema.Alerta);
        aviso.Name = "aviso";
        aviso.AccessibleRole = AccessibleRole.Alert;
        guardar = Tema.Boton(this, "guardar", "&Guardar", 375, 456, 155, 43, 20, true);
        guardar.Tag = servicio.Acceso.Etiqueta(permiso);
        var cancelar = Tema.Boton(this, "cancelar", "&Cancelar", 206, 456, 155, 43, 21);
        cancelar.DialogResult = DialogResult.Cancel;
        guardar.Click += async (_, _) => await Guardar();
        AcceptButton = guardar;
        CancelButton = cancelar;
        Load += (_, _) => FiltroControles.Aplicar(this, servicio.Acceso);
        FormClosing += (_, e) => e.Cancel = guardando;
    }

    protected TextBox Campo(string codigo, string etiqueta, int x, int y, int ancho, int largo,
        int orden, string valor)
    {
        Tema.TextoEn(this, etiqueta, x - 1, y, ancho, 24, 10.5f, true);
        return Tema.Caja(this, codigo, etiqueta, x, y + 28, ancho, largo, orden, valor);
    }

    protected abstract T Recoger();

    private async Task Guardar()
    {
        if (guardando) return;
        aviso.Text = "";
        try
        {
            T modelo = Recoger();
            guardando = true;
            foreach (Control c in Controls) if (c is not Label) c.Enabled = false;
            await Task.Run(() => servicio.Guardar(modelo));
        }
        catch (Exception e) { aviso.Text = Tema.Mensaje(e); }
        finally
        {
            guardando = false;
            foreach (Control c in Controls) if (c is not Label) c.Enabled = true;
            FiltroControles.Aplicar(this, servicio.Acceso);
        }
        if (aviso.Text.Length == 0) DialogResult = DialogResult.OK;
    }
}

public sealed class FrmCliente : FrmEditor<Cliente>
{
    private readonly TextBox nombre, cedula, telefono, direccion, correo;
    public FrmCliente(Clientes servicio, Cliente? cliente = null)
        : base(servicio, cliente?.Id ?? 0, cliente == null ? "Nuevo cliente" : "Editar cliente")
    {
        nombre = Campo("nombre", "Nombre o razón social *", 35, 108, 495, 100, 0, cliente?.Nombre ?? "");
        cedula = Campo("cedula", "Cédula o RUC *", 35, 181, 239, 13, 1, cliente?.Cedula ?? "");
        telefono = Campo("telefono", "Teléfono", 291, 181, 239, 15, 2, cliente?.Telefono ?? "");
        direccion = Campo("direccion", "Dirección", 35, 254, 495, 150, 3, cliente?.Direccion ?? "");
        correo = Campo("correo", "Correo electrónico", 35, 327, 495, 100, 4, cliente?.Correo ?? "");
        Shown += (_, _) => nombre.Focus();
    }

    protected override Cliente Recoger() => new()
    {
        Id = Id, Nombre = nombre.Text, Cedula = cedula.Text, Telefono = telefono.Text,
        Direccion = direccion.Text, Correo = correo.Text
    };
}

public sealed class FrmProducto : FrmEditor<Producto>
{
    private readonly TextBox nombre, codigo, descripcion;
    private readonly NumericUpDown precio, stock;
    private readonly ComboBox categoria;

    public FrmProducto(Productos servicio, Producto? producto = null)
        : base(servicio, producto?.Id ?? 0, producto == null ? "Nuevo producto" : "Editar producto")
    {
        nombre = Campo("nombre", "Nombre del producto *", 35, 108, 495, 100, 0, producto?.Nombre ?? "");
        codigo = Campo("codigo", "Código *", 35, 181, 239, 30, 1, producto?.Codigo ?? "");
        Tema.TextoEn(this, "Categoría *", 290, 181, 239, 24, 10.5f, true);
        categoria = new ComboBox
        {
            Name = "categoria", AccessibleName = "Categoría", Bounds = new Rectangle(291, 209, 239, 31),
            Font = Tema.Fuente(11.5f), TabIndex = 2, DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = "Nombre", ValueMember = "Id", DataSource = servicio.Categorias()
        };
        Controls.Add(categoria);
        precio = Numero("Precio (USD) *", "precio", 35, 3, 2, 99999999.99m, producto?.Precio ?? 0);
        stock = Numero("Stock *", "stock", 291, 4, 0, int.MaxValue, producto?.Stock ?? 0);
        descripcion = Campo("descripcion", "Descripción", 35, 327, 495, 200, 5, producto?.Descripcion ?? "");
        Shown += (_, _) =>
        {
            if (producto != null) categoria.SelectedValue = producto.IdCategoria;
            else categoria.SelectedIndex = -1;
            nombre.Focus();
        };
    }

    private NumericUpDown Numero(string etiqueta, string codigoCampo, int x, int orden,
        int decimales, decimal maximo, decimal valor)
    {
        Tema.TextoEn(this, etiqueta, x - 1, 254, 239, 24, 10.5f, true);
        var numero = new NumericUpDown
        {
            Name = codigoCampo, AccessibleName = etiqueta, Bounds = new Rectangle(x, 282, 239, 30),
            TabIndex = orden, DecimalPlaces = decimales, Maximum = maximo, Minimum = 0,
            Increment = decimales == 0 ? 1 : 0.01m, Value = valor, Font = Tema.Fuente(12)
        };
        Controls.Add(numero);
        return numero;
    }

    protected override Producto Recoger() => new()
    {
        Id = Id, Nombre = nombre.Text, Codigo = codigo.Text, Descripcion = descripcion.Text,
        Precio = precio.Value, Stock = (int)stock.Value, IdCategoria = (categoria.SelectedItem as Categoria)?.Id ?? 0
    };
}

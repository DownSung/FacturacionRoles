using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

public sealed class FrmPrincipal : Form
{
    private readonly IAuthorizationService acceso;
    private readonly Clientes clientes;
    private readonly Productos productos;
    private readonly Label estado;
    private readonly Dictionary<Keys, Action> atajos = new();
    private readonly FlowLayoutPanel modulos;
    private const string Ayuda = "Usa Tab para recorrer las opciones disponibles y Enter para abrirlas.";

    public FrmPrincipal(IAuthorizationService acceso, Clientes clientes, Productos productos)
    {
        this.acceso = acceso;
        this.clientes = clientes;
        this.productos = productos;
        Tema.Ventana(this, "Menú principal", 1060, 586);
        var barra = Tema.Bloque(this, 0, 0, 1060, 78, Tema.Tinta);
        barra.TabIndex = 1;
        Tema.Icono(barra, "Facturación", 28, 14, Tema.Tinta, Tema.Menta);
        Tema.TextoEn(barra, "Facturación", 86, 12, 290, 53, 17, true, Tema.Blanco);
        Tema.TextoEn(barra, acceso.Sesion.Nombre, 435, 19, 287, 39, 11.5f, true,
            Tema.Blanco, ContentAlignment.MiddleRight);
        Tema.Insignia(barra, acceso.Sesion.Rol.ToString(), 738, 24, 104, Tema.Menta, Tema.Acento);
        var salir = Tema.Boton(barra, "salir", "Cerrar &sesión", 869, 19, 152, 40, 0);
        salir.DialogResult = DialogResult.Retry;
        atajos[Keys.Alt | Keys.S] = () => salir.PerformClick();

        Tema.TextoEn(this, "Menú principal", 34, 103, 670, 46, 22, true);
        string alcance = acceso.Permite(Permiso.VerAuditoria)
            ? "Puedes administrar ambos catálogos y revisar los accesos al sistema."
            : acceso.Permite(Permiso.CrearCliente)
                ? "Puedes crear y editar clientes, y consultar el catálogo de productos."
                : "Puedes consultar y buscar clientes y productos. Los cambios están deshabilitados.";
        Tema.TextoEn(this, alcance, 36, 151, 990, 29, 11.5f, false, Tema.Texto);

        modulos = new FlowLayoutPanel
        {
            Name = "modulos", Bounds = new Rectangle(38, 210, 1000, 304), WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight, TabIndex = 0, AccessibleName = "Módulos"
        };
        Controls.Add(modulos);
        AgregarClientes();
        AgregarProductos();
        AgregarAuditoria();
        estado = Tema.TextoEn(this, Ayuda, 36, 530, 988, 32, 10.5f, false, Tema.Texto);
        estado.Name = "estado";
        estado.AccessibleRole = AccessibleRole.StatusBar;
        Load += (_, _) => FiltroControles.Aplicar(this, acceso);
        Shown += (_, _) => modulos.Controls.Find("verClientes", true)[0].Focus();
    }

    private Panel Tarjeta(string titulo, string descripcion, string nivel, Color fondo, Color tinta)
    {
        var panel = new Panel
        {
            Size = new Size(316, 302), BackColor = Tema.Blanco, Margin = new Padding(0, 0, 18, 0),
            AccessibleName = titulo, TabIndex = modulos.Controls.Count
        };
        panel.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, panel.ClientRectangle,
            Tema.Linea, ButtonBorderStyle.Solid);
        modulos.Controls.Add(panel);
        Tema.Icono(panel, titulo, 23, 22, fondo, tinta);
        var (colorFondo, colorTexto) = nivel switch
        {
            "Solo lectura" => (Tema.Hielo, Tema.Azul),
            "Restringido" => (Tema.Fondo, Tema.Texto),
            _ => (Tema.Menta, Tema.Acento)
        };
        Tema.Insignia(panel, nivel, 151, 32, 140, colorFondo, colorTexto);
        Tema.TextoEn(panel, titulo, 21, 87, 275, 35, 16, true);
        Tema.TextoEn(panel, descripcion, 22, 125, 274, 52, 10.8f, false, Tema.Texto,
            ContentAlignment.TopLeft);
        return panel;
    }

    private string Nivel<T>(Catalogo<T> servicio) where T : Registro =>
        acceso.Permite(servicio.Eliminar) ? "Control total" :
        acceso.Permite(servicio.Editar) ? "Crear y editar" : "Solo lectura";

    private void AgregarClientes()
    {
        var panel = Tarjeta("Clientes", "Identificación, teléfono, dirección y correo de cada cliente.",
            Nivel(clientes), Tema.Menta, Tema.Acento);
        Opcion(panel, "verClientes", "Ver &clientes", Keys.C, clientes.Ver, true,
            () => new FrmClientes(clientes));
        Opcion(panel, "nuevoCliente", "+  &Nuevo cliente", Keys.N, clientes.Crear, false,
            () => new FrmCliente(clientes));
    }

    private void AgregarProductos()
    {
        var panel = Tarjeta("Productos", "Precios, categorías y existencias del inventario.",
            Nivel(productos), Tema.Hielo, Tema.Azul);
        Opcion(panel, "verProductos", "Ver &productos", Keys.P, productos.Ver, true,
            () => new FrmProductos(productos));
        Opcion(panel, "nuevoProducto", "+  Nuevo pr&oducto", Keys.O, productos.Crear, false,
            () => new FrmProducto(productos));
    }

    private void AgregarAuditoria()
    {
        bool activo = acceso.Permite(Permiso.VerAuditoria);
        var panel = Tarjeta("Auditoría", "Historial de sesiones e intentos de acceso denegados.",
            activo ? "Habilitado" : "Restringido",
            activo ? Color.FromArgb(255, 241, 211) : Tema.Fondo,
            activo ? Color.FromArgb(152, 85, 0) : Tema.Texto);
        Opcion(panel, "verAuditoria", "Ver &accesos", Keys.A, Permiso.VerAuditoria, true,
            () => new FrmAuditoria(acceso));
        Tema.TextoEn(panel, activo ? "Últimos 100 eventos" : "Disponible solo para Admin",
            21, 235, 274, 42, 10, false, Tema.Texto, ContentAlignment.MiddleCenter);
    }

    private void Opcion(Control panel, string nombre, string texto, Keys tecla, Permiso permiso,
        bool principal, Func<Form> crear)
    {
        var boton = Tema.Boton(panel, nombre, texto, 24, principal ? 185 : 237, 268, 42,
            principal ? 0 : 1, principal);
        boton.Tag = acceso.Etiqueta(permiso);
        // Se oculta el alta rápida cuando solo se permite consultar el catálogo.
        if (!principal && !acceso.Permite(permiso))
        {
            boton.Visible = false;
            Tema.TextoEn(panel, "Creación restringida", 23, 237, 268, 42,
                10, false, Tema.Texto, ContentAlignment.MiddleCenter);
        }

        void Abrir()
        {
            try
            {
                acceso.Exigir(permiso);
                using var pantalla = crear();
                estado.ForeColor = Tema.Texto;
                estado.Text = Ayuda;
                if (pantalla.ShowDialog(this) == DialogResult.OK)
                {
                    estado.Text = "Registro guardado correctamente.";
                    estado.ForeColor = Tema.Acento;
                }
            }
            catch (UnauthorizedAccessException)
            {
                estado.ForeColor = Tema.Alerta;
                estado.Text = "Acceso denegado. Tu rol no permite esta acción. El intento quedó registrado.";
            }
            catch (Exception e) { estado.ForeColor = Tema.Alerta; estado.Text = Tema.Mensaje(e); }
        }
        boton.Click += (_, _) => Abrir();
        atajos[Keys.Alt | tecla] = Abrir;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!atajos.TryGetValue(keyData, out var accion)) return base.ProcessCmdKey(ref msg, keyData);
        accion();
        return true;
    }
}

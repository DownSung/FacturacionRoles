using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

public sealed class FrmIngreso : Form
{
    private readonly Autenticacion autenticacion;
    private readonly TextBox usuario, clave;
    private readonly Label estado;
    private readonly Button entrar;
    private bool verificando;
    public Sesion? Sesion { get; private set; }

    public FrmIngreso(Autenticacion autenticacion)
    {
        this.autenticacion = autenticacion;
        Tema.Ventana(this, "Iniciar sesión", 490, 494);
        BackColor = Tema.Blanco;
        var cabecera = Tema.Bloque(this, 0, 0, 490, 82, Tema.Tinta);
        Tema.Icono(cabecera, "Facturación", 34, 16, Tema.Tinta, Tema.Menta);
        Tema.TextoEn(cabecera, "Facturación", 94, 14, 320, 52, 18, true, Tema.Blanco);
        Tema.TextoEn(this, "Iniciar sesión", 44, 105, 405, 40, 19, true);
        Tema.TextoEn(this, "El menú se adapta al rol de tu cuenta.", 45, 147, 399, 25, 11, false, Tema.Texto);
        Tema.TextoEn(this, "Usuario", 45, 194, 395, 23, 10, true);
        usuario = Tema.Caja(this, "usuario", "Usuario", 46, 221, 398, 50, 0);
        Tema.TextoEn(this, "Contraseña", 45, 263, 395, 23, 10, true);
        clave = Tema.Caja(this, "clave", "Contraseña", 46, 290, 398, 72, 1);
        clave.UseSystemPasswordChar = true;
        var ver = new CheckBox { Text = "Mostrar &contraseña", Bounds = new Rectangle(46, 327, 328, 25),
            TabIndex = 2, AccessibleName = "Mostrar contraseña" };
        ver.CheckedChanged += (_, _) => clave.UseSystemPasswordChar = !ver.Checked;
        Controls.Add(ver);
        estado = Tema.TextoEn(this, "", 44, 356, 402, 46, 10.2f, false, Tema.Alerta);
        entrar = Tema.Boton(this, "entrar", "&Ingresar", 46, 411, 398, 46, 3, true);
        entrar.Click += async (_, _) => await Ingresar();
        AcceptButton = entrar;
        Shown += (_, _) => usuario.Focus();
        FormClosing += (_, e) => e.Cancel = verificando;
    }

    private async Task Ingresar()
    {
        if (verificando) return;
        if (string.IsNullOrWhiteSpace(usuario.Text) || clave.Text.Length == 0)
        {
            estado.Text = "Escribe tu usuario y contraseña.";
            return;
        }
        string cuenta = usuario.Text, contrasena = clave.Text;
        estado.ForeColor = Tema.Texto;
        estado.Text = "Verificando tus datos…";
        verificando = true;
        entrar.Enabled = usuario.Enabled = clave.Enabled = false;
        clave.Clear();
        try
        {
            Sesion = await Task.Run(() => autenticacion.Entrar(cuenta, contrasena));
            if (Sesion == null) estado.Text = "No se pudo iniciar sesión. Revisa tus datos.";
        }
        catch (Exception e) { estado.Text = Tema.Mensaje(e); }
        finally
        {
            verificando = false;
            entrar.Enabled = usuario.Enabled = clave.Enabled = true;
            estado.ForeColor = Tema.Alerta;
        }
        if (Sesion != null) DialogResult = DialogResult.OK;
        else clave.Focus();
    }
}

using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

internal static class FiltroControles
{
    public static void Aplicar(Control contenedor, IAuthorizationService acceso)
    {
        foreach (Control control in contenedor.Controls)
        {
            if (control.Tag is string roles)
            {
                bool permitido = acceso.PermiteEtiqueta(roles);
                control.Enabled = permitido;
                control.TabStop = permitido;
                control.AccessibleDescription = permitido
                    ? "Disponible para tu rol." : "Tu rol no tiene permiso para esta acción.";
                if (!permitido && control is Button boton)
                {
                    boton.BackColor = Tema.Fondo;
                    boton.FlatAppearance.BorderColor = Tema.Linea;
                }
            }
            if (control.HasChildren) Aplicar(control, acceso);
        }
    }
}

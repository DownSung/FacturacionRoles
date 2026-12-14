using System;
using System.Drawing;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

public sealed class FrmAuditoria : Form
{
    public FrmAuditoria(IAuthorizationService acceso)
    {
        string[] eventos = acceso.LeerBitacora();
        Tema.Ventana(this, "Auditoría", 970, 538);
        Tema.TextoEn(this, "Registro de accesos", 27, 18, 700, 43, 19, true);
        Tema.TextoEn(this, "Los eventos más recientes se muestran primero. Se conservan los identificadores de usuario.",
            29, 65, 900, 29, 10.5f, false, Tema.Texto);
        var tabla = Tablas.Crear(this, new Rectangle(30, 110, 910, 344), "Registro de accesos");
        tabla.TabIndex = 0;
        Tablas.Columna(tabla, "Fecha y hora", "Fecha", 235);
        Tablas.Columna(tabla, "Evento", "Evento", 200);
        Tablas.Columna(tabla, "ID usuario", "Id", 105);
        Tablas.Columna(tabla, "Rol", "Rol", 125);
        Tablas.Columna(tabla, "Acción", "Accion", 190);
        foreach (var evento in eventos)
        {
            string[] fila = evento.Split('|');
            if (fila.Length != 5) continue;
            fila[1] = fila[1].Replace('_', ' ');
            int indice = tabla.Rows.Add(fila);
            if (fila[1].EndsWith("DENEGADO", StringComparison.Ordinal))
            {
                var celda = tabla.Rows[indice].Cells["Evento"];
                celda.Style.ForeColor = Tema.Alerta;
                celda.Style.SelectionForeColor = Tema.Alerta;
            }
        }
        var volver = Tema.Boton(this, "volver", "&Volver", 795, 473, 145, 42, 1);
        volver.DialogResult = DialogResult.Cancel;
        CancelButton = volver;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
        DialogResult = DialogResult.Cancel;
        return true;
    }
}

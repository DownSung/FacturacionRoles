using System.Drawing;
using System.Windows.Forms;

namespace Facturacion.WinForms;

internal static class Tablas
{
    internal static DataGridView Crear(Control padre, Rectangle bounds, string nombre)
    {
        var tabla = new DataGridView
        {
            Name = "tabla", AccessibleName = nombre, Bounds = bounds, AutoGenerateColumns = false,
            ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false, RowHeadersVisible = false, BackgroundColor = Tema.Blanco,
            GridColor = Tema.Linea, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            BorderStyle = BorderStyle.None, MultiSelect = false, EnableHeadersVisualStyles = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, StandardTab = true,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 42, SelectionMode = DataGridViewSelectionMode.FullRowSelect
        };
        tabla.RowTemplate.Height = 40;
        tabla.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Tema.Tinta, ForeColor = Tema.Blanco, Font = Tema.Fuente(10, true),
            Padding = new Padding(7, 0, 0, 0), Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        tabla.DefaultCellStyle = new DataGridViewCellStyle
        {
            SelectionBackColor = Tema.Menta, SelectionForeColor = Tema.Tinta,
            BackColor = Tema.Blanco, ForeColor = Tema.Tinta, Padding = new Padding(7, 0, 3, 0),
            Font = Tema.Fuente(10)
        };
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        padre.Controls.Add(tabla);
        return tabla;
    }

    internal static void Columna(DataGridView tabla, string titulo, string campo, int peso, string formato = "")
    {
        var columna = new DataGridViewTextBoxColumn
        {
            HeaderText = titulo, Name = campo, DataPropertyName = campo,
            FillWeight = peso, MinimumWidth = 68, SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (formato.Length > 0) columna.DefaultCellStyle.Format = formato;
        tabla.Columns.Add(columna);
    }
}

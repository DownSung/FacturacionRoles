using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Facturacion.Core;

namespace Facturacion.WinForms;

internal static class Tema
{
    internal static readonly Color Tinta = Color.FromArgb(21, 40, 61);
    internal static readonly Color Fondo = Color.FromArgb(242, 246, 249);
    internal static readonly Color Linea = Color.FromArgb(211, 221, 230);
    internal static readonly Color Texto = Color.FromArgb(69, 90, 111);
    internal static readonly Color Acento = Color.FromArgb(0, 106, 97);
    internal static readonly Color Menta = Color.FromArgb(213, 244, 234);
    internal static readonly Color Azul = Color.FromArgb(28, 81, 160);
    internal static readonly Color Hielo = Color.FromArgb(227, 239, 255);
    internal static readonly Color Alerta = Color.FromArgb(165, 47, 47);
    internal static readonly Color Blanco = Color.White;

    internal static Font Fuente(float tamano, bool negrita = false) =>
        new(Environment.OSVersion.Platform == PlatformID.Win32NT ? "Segoe UI" : "Liberation Sans",
            tamano, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);

    internal static void Ventana(Form f, string titulo, int ancho, int alto)
    {
        f.Text = "Facturación  |  " + titulo;
        f.StartPosition = FormStartPosition.CenterScreen;
        f.FormBorderStyle = FormBorderStyle.FixedSingle;
        f.MaximizeBox = false;
        f.ShowIcon = false;
        f.Font = Fuente(10.5f);
        f.ForeColor = Tinta;
        f.BackColor = Fondo;
        f.ClientSize = new Size(ancho, alto);
        f.AutoScaleDimensions = new SizeF(96, 96);
        f.AutoScaleMode = AutoScaleMode.Dpi;
    }

    internal static Label TextoEn(Control padre, string texto, int x, int y, int ancho, int alto,
        float tamano = 10.5f, bool negrita = false, Color? color = null,
        ContentAlignment alineacion = ContentAlignment.MiddleLeft)
    {
        var label = new Label
        {
            Bounds = new Rectangle(x, y, ancho, alto), Text = texto, Font = Fuente(tamano, negrita),
            ForeColor = color ?? Tinta, TextAlign = alineacion, UseMnemonic = false,
            BackColor = Color.Transparent, TabStop = false, AutoEllipsis = true
        };
        padre.Controls.Add(label);
        return label;
    }

    internal static Button Boton(Control padre, string nombre, string texto, int x, int y,
        int ancho, int alto, int orden, bool principal = false)
    {
        var boton = new Button
        {
            Name = nombre, AccessibleName = texto.Replace("&", ""), Text = texto,
            Bounds = new Rectangle(x, y, ancho, alto), Cursor = Cursors.Hand, TabIndex = orden,
            FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, Font = Fuente(10.5f, true),
            BackColor = principal ? Acento : Blanco, ForeColor = principal ? Blanco : Tinta
        };
        boton.FlatAppearance.BorderColor = principal ? Acento : Linea;
        boton.FlatAppearance.BorderSize = 1;
        boton.FlatAppearance.MouseOverBackColor = principal ? Color.FromArgb(0, 83, 76) : Hielo;
        boton.FlatAppearance.MouseDownBackColor = principal ? Tinta : Linea;
        padre.Controls.Add(boton);
        return boton;
    }

    internal static TextBox Caja(Control padre, string nombre, string etiqueta, int x, int y,
        int ancho, int largo, int orden, string valor = "")
    {
        var caja = new TextBox
        {
            Name = nombre, AccessibleName = etiqueta, Text = valor, MaxLength = largo,
            Bounds = new Rectangle(x, y, ancho, 30), Font = Fuente(12), TabIndex = orden,
            ForeColor = Tinta, BackColor = Blanco, BorderStyle = BorderStyle.FixedSingle
        };
        padre.Controls.Add(caja);
        return caja;
    }

    internal static Panel Bloque(Control padre, int x, int y, int ancho, int alto, Color color)
    {
        var panel = new Panel { Bounds = new Rectangle(x, y, ancho, alto), BackColor = color };
        padre.Controls.Add(panel);
        return panel;
    }

    internal static void Insignia(Control padre, string texto, int x, int y, int ancho, Color fondo, Color letra)
    {
        var etiqueta = TextoEn(padre, texto, x, y, ancho, 29, 9.8f, true, letra, ContentAlignment.MiddleCenter);
        etiqueta.BackColor = fondo;
    }

    internal static void Icono(Control padre, string tipo, int x, int y, Color fondo, Color trazo)
    {
        var lienzo = Bloque(padre, x, y, 50, 50, fondo);
        lienzo.AccessibleRole = AccessibleRole.Graphic;
        lienzo.AccessibleName = tipo;
        lienzo.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(lienzo.Width / 50f, lienzo.Height / 50f);
            using var p = new Pen(trazo, 2.2f) { LineJoin = LineJoin.Round,
                StartCap = LineCap.Round, EndCap = LineCap.Round };
            if (tipo == "Clientes")
            {
                g.DrawEllipse(p, 14, 12, 12, 12);
                g.DrawArc(p, 9, 28, 22, 18, 180, 180);
                g.DrawArc(p, 23, 12, 12, 12, -70, 140);
                g.DrawArc(p, 21, 28, 20, 18, -90, 90);
            }
            else if (tipo == "Productos")
            {
                g.DrawPolygon(p, new Point[] { new(25, 9), new(39, 17), new(39, 33),
                    new(25, 41), new(11, 33), new(11, 17) });
                g.DrawLines(p, new Point[] { new(11, 17), new(25, 25), new(39, 17) });
                g.DrawLine(p, 25, 25, 25, 41);
                g.DrawLine(p, 18, 13, 32, 21);
            }
            else if (tipo == "Auditoría")
            {
                g.DrawPolygon(p, new Point[] { new(25, 9), new(38, 14), new(37, 27),
                    new(33, 34), new(25, 40), new(17, 34), new(13, 27), new(12, 14) });
                g.DrawLines(p, new Point[] { new(19, 24), new(23, 28), new(31, 20) });
            }
            else
            {
                g.DrawPolygon(p, new Point[] { new(14, 10), new(36, 10), new(36, 40), new(30, 36),
                    new(25, 40), new(20, 36), new(14, 40) });
                g.DrawLine(p, 20, 18, 30, 18);
                g.DrawLine(p, 20, 24, 30, 24);
                g.DrawLine(p, 20, 30, 26, 30);
            }
        };
    }

    internal static string Mensaje(Exception error) => error switch
    {
        ReglaException => error.Message,
        UnauthorizedAccessException => "Acceso denegado. Revisa los permisos de la sesión.",
        _ => "No se pudo completar la operación. Revisa la conexión y vuelve a intentarlo."
    };
}

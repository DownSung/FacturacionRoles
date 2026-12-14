using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text;
using Facturacion.Core;

namespace Facturacion.Datos;

public sealed class Bitacora : IBitacora
{
    private readonly string archivo;
    private readonly bool eventosWindows;
    private readonly object sincronizar = new();
    private const string Fuente = "FacturacionRoles";

    public Bitacora(string directorio, bool eventosWindows = true)
    {
        Directory.CreateDirectory(directorio);
        archivo = Path.Combine(directorio, "accesos.log");
        this.eventosWindows = eventosWindows && Environment.OSVersion.Platform == PlatformID.Win32NT;
    }

    public void Escribir(string evento, Sesion? sesion = null, Permiso? permiso = null)
    {
        // Solo se guardan códigos internos. Sin claves, cadenas de conexión ni texto del formulario.
        string linea = string.Join("|", DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"),
            evento, sesion?.IdUsuario.ToString() ?? "-", sesion?.Rol.ToString() ?? "-",
            permiso?.ToString() ?? "-");
        lock (sincronizar)
        {
            try { File.AppendAllText(archivo, linea + Environment.NewLine, Encoding.UTF8); }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException)
            {
                throw new ReglaException("No se pudo escribir la bitácora. Revisa los permisos de la carpeta local.");
            }
        }

        // Registro adicional opcional, si un administrador ya instaló la fuente en Windows.
        if (!eventosWindows || !evento.EndsWith("DENEGADO", StringComparison.Ordinal)) return;
        try
        {
            if (EventLog.SourceExists(Fuente))
                EventLog.WriteEntry(Fuente, linea, EventLogEntryType.Warning, 1001);
        }
        catch (Exception e) when (e is SecurityException or InvalidOperationException
            or System.ComponentModel.Win32Exception or UnauthorizedAccessException or ArgumentException)
        {
            Trace.TraceWarning("Visor de eventos no disponible. El intento consta en accesos.log.");
        }
    }

    public string[] Ultimos()
    {
        var ultimos = new Queue<string>();
        lock (sincronizar)
        {
            if (!File.Exists(archivo)) return Array.Empty<string>();
            foreach (string linea in File.ReadLines(archivo))
            {
                if (ultimos.Count == 100) ultimos.Dequeue();
                ultimos.Enqueue(linea);
            }
        }
        string[] resultado = ultimos.ToArray();
        Array.Reverse(resultado);
        return resultado;
    }
}

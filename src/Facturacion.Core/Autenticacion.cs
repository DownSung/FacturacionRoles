using System;
using System.Text;

namespace Facturacion.Core;

public enum Rol { Admin, Operador, Consulta }

public sealed class Sesion
{
    public int IdUsuario { get; }
    public string Nombre { get; }
    public Rol Rol { get; }

    internal Sesion(int idUsuario, string nombre, Rol rol)
    {
        IdUsuario = idUsuario;
        Nombre = nombre;
        Rol = rol;
    }
}

public sealed class Autenticacion
{
    private readonly IUsuarios usuarios;
    private readonly IBitacora bitacora;

    // Si la cuenta no existe, también se realiza la comparación con bcrypt.
    private const string HashAlterno = "$2b$12$YFCFi9OZ4tSzXasj6s6oje" +
        "deGFMtQhkxViCuhqb9Gw8qQrILwzxq6";

    public Autenticacion(IUsuarios usuarios, IBitacora bitacora)
    {
        this.usuarios = usuarios;
        this.bitacora = bitacora;
    }

    public Sesion? Entrar(string usuario, string clave)
    {
        usuario = usuario.Trim();
        if (usuario.Length is 0 or > 50 || clave.Length == 0 || Encoding.UTF8.GetByteCount(clave) > 72)
            return Rechazar();

        Credencial? cuenta = usuarios.Buscar(usuario);
        bool correcta = BCrypt.Net.BCrypt.Verify(clave, cuenta?.Hash ?? HashAlterno);

        // Se rechazan cuentas inactivas, roles no registrados y valores numéricos.
        if (!correcta || cuenta == null || !cuenta.Activa ||
            !Enum.IsDefined(typeof(Rol), cuenta.Rol))
            return Rechazar();

        var rol = (Rol)Enum.Parse(typeof(Rol), cuenta.Rol);
        var sesion = new Sesion(cuenta.Id, cuenta.Nombre, rol);
        bitacora.Escribir("ENTRADA", sesion);
        return sesion;
    }

    private Sesion? Rechazar()
    {
        bitacora.Escribir("LOGIN_DENEGADO");
        return null;
    }
}

using System;
using System.Linq;

namespace Facturacion.Core;

public enum Permiso
{
    VerClientes, CrearCliente, EditarCliente, EliminarCliente,
    VerProductos, CrearProducto, EditarProducto, EliminarProducto,
    VerAuditoria
}

public interface IAuthorizationService
{
    Sesion Sesion { get; }
    string Etiqueta(Permiso permiso);
    bool PermiteEtiqueta(string roles);
    bool Permite(Permiso permiso);
    void Exigir(Permiso permiso);
    string[] LeerBitacora();
    void Cerrar();
}

public sealed class Autorizacion : IAuthorizationService
{
    private readonly IBitacora bitacora;
    private bool cerrada;
    public Sesion Sesion { get; }

    public Autorizacion(Sesion sesion, IBitacora bitacora)
    {
        Sesion = sesion;
        this.bitacora = bitacora;
    }

    // Única matriz de permisos para el menú, los atajos y los servicios de negocio.
    public string Etiqueta(Permiso permiso) => permiso switch
    {
        Permiso.VerClientes or Permiso.VerProductos => "Admin,Operador,Consulta",
        Permiso.CrearCliente or Permiso.EditarCliente => "Admin,Operador",
        Permiso.EliminarCliente or Permiso.CrearProducto or Permiso.EditarProducto
            or Permiso.EliminarProducto or Permiso.VerAuditoria => "Admin",
        _ => ""
    };

    public bool PermiteEtiqueta(string roles) =>
        !cerrada && roles.Split(',').Any(r => r.Trim() == Sesion.Rol.ToString());

    public bool Permite(Permiso permiso) => PermiteEtiqueta(Etiqueta(permiso));

    public void Exigir(Permiso permiso)
    {
        if (Permite(permiso)) return;

        bitacora.Escribir("ACCESO_DENEGADO", Sesion, permiso);
        throw new UnauthorizedAccessException("Tu rol no permite esta acción. El intento quedó registrado.");
    }

    public string[] LeerBitacora()
    {
        Exigir(Permiso.VerAuditoria);
        return bitacora.Ultimos();
    }

    public void Cerrar()
    {
        if (cerrada) return;
        cerrada = true;
        bitacora.Escribir("SALIDA", Sesion);
    }
}

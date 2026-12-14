using System;
using System.Collections.Generic;

namespace Facturacion.Core;

public abstract class Registro
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public sealed class Cliente : Registro
{
    public string Cedula { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Correo { get; set; } = "";
}

public sealed class Producto : Registro
{
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public int IdCategoria { get; set; }
    public string Categoria { get; set; } = "";
}

public sealed class Categoria : Registro { }

// La credencial permanece entre los datos y el servicio de autenticación.
public sealed class Credencial
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Hash { get; set; } = "";
    public bool Activa { get; set; }
}

public interface IUsuarios
{
    Credencial? Buscar(string usuario);
}

public interface IRepositorio<T> where T : Registro
{
    List<T> Listar();
    void Crear(T registro);
    void Actualizar(T registro);
    void Eliminar(int id);
}

public interface IProductos : IRepositorio<Producto>
{
    List<Categoria> Categorias();
}

public interface IBitacora
{
    void Escribir(string evento, Sesion? sesion = null, Permiso? permiso = null);
    string[] Ultimos();
}

// Solo estos mensajes están pensados para mostrarse directamente al usuario.
public sealed class ReglaException : Exception
{
    public ReglaException(string mensaje) : base(mensaje) { }
}

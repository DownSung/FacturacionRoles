using System;
using System.Collections.Generic;
using System.Data.Common;
using Facturacion.Core;

namespace Facturacion.Datos;

public sealed class UsuariosSql : IUsuarios
{
    private readonly BaseDatos db;
    public UsuariosSql(BaseDatos db) => this.db = db;

    public Credencial? Buscar(string usuario)
    {
        const string sql = @"SELECT u.id_usuario, u.nombre, u.clave_hash, u.estado, r.nombre
            FROM usuarios u INNER JOIN roles r ON r.id_rol = u.id_rol WHERE u.usuario = @usuario";
        using var conexion = db.Abrir();
        using var cmd = BaseDatos.Comando(conexion, sql, ("@usuario", usuario));
        using var fila = cmd.ExecuteReader();
        if (!fila.Read()) return null;
        return new Credencial
        {
            Id = fila.GetInt32(0), Nombre = fila.GetString(1), Hash = fila.GetString(2),
            Activa = fila.GetString(3) == "Activo", Rol = fila.GetString(4)
        };
    }
}

public abstract class LecturaSql
{
    protected readonly BaseDatos Db;
    protected LecturaSql(BaseDatos db) => Db = db;

    protected List<T> Consultar<T>(string sql, Func<DbDataReader,T> mapear)
    {
        using var conexion = Db.Abrir();
        using var cmd = BaseDatos.Comando(conexion, sql);
        using var fila = cmd.ExecuteReader();
        var lista = new List<T>();
        while (fila.Read()) lista.Add(mapear(fila));
        return lista;
    }

    protected static string Texto(DbDataReader fila, int columna) =>
        fila.IsDBNull(columna) ? "" : fila.GetString(columna);
}

public sealed class ClientesSql : LecturaSql, IRepositorio<Cliente>
{
    public ClientesSql(BaseDatos db) : base(db) { }

    public List<Cliente> Listar() => Consultar(
        "SELECT id_cliente,cedula,nombre,telefono,direccion,correo FROM clientes ORDER BY nombre",
        f => new Cliente
        {
            Id = f.GetInt32(0), Cedula = f.GetString(1), Nombre = f.GetString(2),
            Telefono = Texto(f, 3), Direccion = Texto(f, 4), Correo = Texto(f, 5)
        });

    public void Crear(Cliente c) => Db.Cambiar(
        @"INSERT INTO clientes (cedula,nombre,telefono,direccion,correo)
          VALUES (@cedula,@nombre,@telefono,@direccion,@correo)",
        ("@cedula", c.Cedula), ("@nombre", c.Nombre), ("@telefono", c.Telefono),
        ("@direccion", c.Direccion), ("@correo", c.Correo));

    public void Actualizar(Cliente c) => Db.Cambiar(
        @"UPDATE clientes SET cedula=@cedula,nombre=@nombre,telefono=@telefono,
          direccion=@direccion,correo=@correo WHERE id_cliente=@id",
        ("@cedula", c.Cedula), ("@nombre", c.Nombre), ("@telefono", c.Telefono),
        ("@direccion", c.Direccion), ("@correo", c.Correo), ("@id", c.Id));

    public void Eliminar(int id) =>
        Db.Cambiar("DELETE FROM clientes WHERE id_cliente=@id", ("@id", id));
}

public sealed class ProductosSql : LecturaSql, IProductos
{
    public ProductosSql(BaseDatos db) : base(db) { }

    public List<Producto> Listar() => Consultar(
        @"SELECT p.id_producto,p.codigo,p.nombre,p.descripcion,p.precio,p.stock,
          p.id_categoria,c.nombre FROM productos p
          INNER JOIN categorias c ON p.id_categoria=c.id_categoria ORDER BY p.nombre",
        f => new Producto
        {
            Id = f.GetInt32(0), Codigo = f.GetString(1), Nombre = f.GetString(2),
            Descripcion = Texto(f, 3), Precio = f.GetDecimal(4), Stock = f.GetInt32(5),
            IdCategoria = f.GetInt32(6), Categoria = f.GetString(7)
        });

    public List<Categoria> Categorias() => Consultar(
        "SELECT id_categoria,nombre FROM categorias ORDER BY nombre",
        f => new Categoria { Id = f.GetInt32(0), Nombre = f.GetString(1) });

    public void Crear(Producto p) => Db.Cambiar(
        @"INSERT INTO productos (codigo,nombre,descripcion,precio,stock,id_categoria)
          VALUES (@codigo,@nombre,@descripcion,@precio,@stock,@cat)",
        ("@codigo", p.Codigo), ("@nombre", p.Nombre), ("@descripcion", p.Descripcion),
        ("@precio", p.Precio), ("@stock", p.Stock), ("@cat", p.IdCategoria));

    public void Actualizar(Producto p) => Db.Cambiar(
        @"UPDATE productos SET codigo=@codigo,nombre=@nombre,descripcion=@descripcion,
          precio=@precio,stock=@stock,id_categoria=@cat WHERE id_producto=@id",
        ("@codigo", p.Codigo), ("@nombre", p.Nombre), ("@descripcion", p.Descripcion),
        ("@precio", p.Precio), ("@stock", p.Stock), ("@cat", p.IdCategoria), ("@id", p.Id));

    public void Eliminar(int id) =>
        Db.Cambiar("DELETE FROM productos WHERE id_producto=@id", ("@id", id));
}

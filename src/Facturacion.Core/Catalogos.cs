using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Facturacion.Core;

public abstract class Catalogo<T> where T : Registro
{
    private readonly IRepositorio<T> datos;
    public IAuthorizationService Acceso { get; }
    public Permiso Ver { get; }
    public Permiso Crear { get; }
    public Permiso Editar { get; }
    public Permiso Eliminar { get; }

    protected Catalogo(IRepositorio<T> datos, IAuthorizationService acceso,
        Permiso ver, Permiso crear, Permiso editar, Permiso eliminar)
    {
        this.datos = datos;
        Acceso = acceso;
        Ver = ver;
        Crear = crear;
        Editar = editar;
        Eliminar = eliminar;
    }

    public List<T> Listar()
    {
        Acceso.Exigir(Ver);
        return datos.Listar();
    }

    public void Guardar(T registro)
    {
        bool esNuevo = registro.Id == 0;
        Acceso.Exigir(esNuevo ? Crear : Editar);
        if (registro.Id < 0) throw new ReglaException("El identificador no es válido.");
        registro.Nombre = registro.Nombre.Trim();
        if (registro.Nombre.Length is < 2 or > 100)
            throw new ReglaException("Escribe un nombre de 2 a 100 caracteres.");
        Validar(registro);

        if (esNuevo) datos.Crear(registro);
        else datos.Actualizar(registro);
    }

    public void Borrar(int id)
    {
        Acceso.Exigir(Eliminar);
        if (id <= 0) throw new ReglaException("Selecciona una fila para eliminar.");
        datos.Eliminar(id);
    }

    protected abstract void Validar(T registro);
}

public sealed class Clientes : Catalogo<Cliente>
{
    public Clientes(IRepositorio<Cliente> datos, IAuthorizationService acceso)
        : base(datos, acceso, Permiso.VerClientes, Permiso.CrearCliente,
            Permiso.EditarCliente, Permiso.EliminarCliente) { }

    protected override void Validar(Cliente c)
    {
        c.Cedula = c.Cedula.Trim();
        c.Telefono = c.Telefono.Trim();
        c.Direccion = c.Direccion.Trim();
        c.Correo = c.Correo.Trim();
        if (!Regex.IsMatch(c.Cedula, @"\A[0-9]{10}([0-9]{3})?\z"))
            throw new ReglaException("La cédula debe tener 10 dígitos y el RUC, 13.");
        if (c.Telefono.Length != 0 && !Regex.IsMatch(c.Telefono, @"\A[0-9]{7,15}\z"))
            throw new ReglaException("El teléfono debe tener entre 7 y 15 dígitos.");
        if (c.Direccion.Length > 150) throw new ReglaException("La dirección supera 150 caracteres.");
        if (c.Correo.Length == 0) return;
        try
        {
            if (c.Correo.Length > 100 || new MailAddress(c.Correo).Address != c.Correo)
                throw new FormatException();
        }
        catch (FormatException) { throw new ReglaException("Revisa la dirección de correo electrónico."); }
    }
}

public sealed class Productos : Catalogo<Producto>
{
    private readonly IProductos productos;
    public Productos(IProductos datos, IAuthorizationService acceso)
        : base(datos, acceso, Permiso.VerProductos, Permiso.CrearProducto,
            Permiso.EditarProducto, Permiso.EliminarProducto) => productos = datos;

    public List<Categoria> Categorias()
    {
        Acceso.Exigir(Ver);
        return productos.Categorias();
    }

    protected override void Validar(Producto p)
    {
        p.Codigo = p.Codigo.Trim().ToUpperInvariant();
        p.Descripcion = p.Descripcion.Trim();
        if (p.Codigo.Length is 0 or > 30)
            throw new ReglaException("El código es obligatorio y admite hasta 30 caracteres.");
        if (p.Descripcion.Length > 200)
            throw new ReglaException("La descripción supera 200 caracteres.");
        if (p.Precio is < 0 or > 99999999.99m || Math.Round(p.Precio, 2) != p.Precio)
            throw new ReglaException("El precio debe ser positivo o cero y tener hasta dos decimales.");
        if (p.Stock < 0) throw new ReglaException("El stock no puede ser negativo.");
        if (p.IdCategoria <= 0) throw new ReglaException("Selecciona una categoría.");
    }
}

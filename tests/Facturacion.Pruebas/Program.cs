using System;
using System.IO;
using System.Linq;
using Facturacion.Core;
using Facturacion.Datos;

namespace Facturacion.Pruebas;

internal static partial class Program
{
    private static int total;
    private static void Verificar(bool correcto, string caso)
    {
        if (!correcto) throw new Exception("FALLÓ: " + caso);
        Console.WriteLine($"{++total:00}  OK  {caso}");
    }

    private static void Esperar<TError>(Action accion, string caso) where TError : Exception
    {
        try { accion(); }
        catch (TError) { Verificar(true, caso); return; }
        throw new Exception("No se bloqueó: " + caso);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string dir = Path.Combine(Path.GetTempPath(), "FacturacionPruebas-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            bool servidor = args.Contains("--mariadb");
            string archivo = Path.Combine(dir, "pruebas.sqlite");
            var db = servidor
                ? BaseDatos.MariaDB(Environment.GetEnvironmentVariable("FACTURACION_PRUEBA_MARIADB")
                    ?? throw new Exception("Falta FACTURACION_PRUEBA_MARIADB para la base de prueba."))
                : BaseDatos.Local(archivo);
            Console.WriteLine("Motor: " + db.Motor);
            var log = new Bitacora(dir, false);
            var auth = new Autenticacion(new UsuariosSql(db), log);
            Verificar(auth.Entrar("admin", "invalida") == null, "Contraseña incorrecta");
            Verificar(auth.Entrar("sin_cuenta", "invalida") == null, "Usuario inexistente");
            var admin = new Autorizacion(auth.Entrar("admin", "Admin2026!")!, log);
            var operador = new Autorizacion(auth.Entrar("operador", "Opera2026!")!, log);
            var consulta = new Autorizacion(auth.Entrar("consulta", "Lee2026!")!, log);
            Verificar(admin.Sesion.Rol == Rol.Admin && operador.Sesion.Rol == Rol.Operador &&
                consulta.Sesion.Rol == Rol.Consulta, "Lectura de tres roles desde la base");
            Verificar(!admin.Permite((Permiso)999) && !admin.PermiteEtiqueta("SuperAdmin"),
                "Se deniegan permisos desconocidos y coincidencias parciales");
            Verificar(operador.PermiteEtiqueta("Admin, Operador"), "Comparación exacta de roles");
            var rc = new ClientesSql(db);
            var rp = new ProductosSql(db);
            var ca = new Clientes(rc, admin);
            var pa = new Productos(rp, admin);
            var co = new Clientes(rc, operador);
            var po = new Productos(rp, operador);
            var cc = new Clientes(rc, consulta);
            var pc = new Productos(rp, consulta);
            int n = cc.Listar().Count, m = pc.Listar().Count;
            Verificar(n >= 2 && m >= 2 && pc.Categorias().Count >= 2, "Consulta puede leer ambos catálogos");

            var c = new Cliente { Nombre = "Prueba O'Neil", Cedula = "0000000998", Correo = "test@example.org" };
            var p = new Producto { Nombre = "Prueba de producto", Codigo = "XY-TEST", IdCategoria = 1,
                Precio = 12.35m, Stock = 3 };
            Esperar<UnauthorizedAccessException>(() => cc.Guardar(c), "Consulta no puede crear clientes");
            Esperar<UnauthorizedAccessException>(() => cc.Guardar(new Cliente { Id = 1 }), "Consulta no puede editar");
            Esperar<UnauthorizedAccessException>(() => cc.Borrar(1), "Consulta no puede eliminar clientes");
            Esperar<UnauthorizedAccessException>(() => po.Guardar(p), "Operador no puede crear productos");
            Esperar<UnauthorizedAccessException>(() => po.Guardar(new Producto { Id = 1 }), "Operador no puede editar productos");
            Esperar<UnauthorizedAccessException>(() => po.Borrar(1), "Operador no puede eliminar productos");
            Esperar<UnauthorizedAccessException>(() => co.Borrar(1), "Operador no puede eliminar clientes");
            Esperar<UnauthorizedAccessException>(() => pc.Guardar(p), "Consulta no puede crear productos");
            Esperar<UnauthorizedAccessException>(() => pc.Guardar(new Producto { Id = 1 }), "Consulta no puede editar productos");
            Esperar<UnauthorizedAccessException>(() => pc.Borrar(1), "Consulta no puede eliminar productos");
            Esperar<UnauthorizedAccessException>(() => consulta.LeerBitacora(), "Bitácora restringida");
            Esperar<UnauthorizedAccessException>(() => operador.LeerBitacora(), "Operador sin acceso a la bitácora");
            Verificar(admin.LeerBitacora().Count(x => x.Contains("ACCESO_DENEGADO")) == 12 &&
                admin.LeerBitacora().Count(x => x.Contains("LOGIN_DENEGADO")) == 2, "Registro de cada denegación");
            Verificar(admin.LeerBitacora().All(x => !x.Contains("2026!") && !x.Contains("invalida")),
                "Bitácora sin contraseñas");
            Esperar<ReglaException>(() => ca.Guardar(new Cliente { Nombre = "Prueba", Cedula = "123" }), "Cédula corta");
            Esperar<ReglaException>(() => pa.Guardar(new Producto { Nombre = "Prueba", Codigo = "BAD",
                Precio = -1, IdCategoria = 1 }), "Precio negativo");
            Esperar<ReglaException>(() => pa.Guardar(new Producto { Nombre = "Prueba", Codigo = "BAD",
                Stock = -1, IdCategoria = 1 }), "Stock negativo");
            Esperar<ReglaException>(() => ca.Borrar(1), "No se elimina el cliente de la factura de muestra");
            Esperar<ReglaException>(() => pa.Borrar(1), "No se elimina el producto facturado");

            co.Guardar(c);
            c = ca.Listar().Single(x => x.Cedula == c.Cedula);
            Verificar(c.Nombre == "Prueba O'Neil" && c.Id > 0, "Crear y leer un cliente con apóstrofo");
            Esperar<ReglaException>(() => ca.Guardar(new Cliente { Nombre = "Otro", Cedula = c.Cedula }),
                "Cédula única");
            c.Nombre = "Cliente modificado";
            co.Guardar(c);
            Verificar(cc.Listar().Single(x => x.Id == c.Id).Nombre == c.Nombre, "Operador edita un cliente");
            ca.Borrar(c.Id);
            Verificar(cc.Listar().Count == n && cc.Listar().All(x => x.Id != c.Id), "Admin elimina un cliente");
            pa.Guardar(p);
            p = pc.Listar().Single(x => x.Codigo == p.Codigo);
            Verificar(p.Precio == 12.35m && p.Id > 0, "Crear y leer un producto con centavos");
            Esperar<ReglaException>(() => pa.Guardar(new Producto { Nombre = "Otro", Codigo = p.Codigo, IdCategoria = 1 }),
                "Código único");
            p.Precio = 9.99m;
            p.IdCategoria = 2;
            p.Stock = 14;
            pa.Guardar(p);
            var guardado = po.Listar().Single(x => x.Id == p.Id);
            Verificar(guardado.Precio == 9.99m && guardado.Stock == 14 && guardado.IdCategoria == 2,
                "Editar precio, stock y categoría");
            pa.Borrar(p.Id);
            Verificar(pc.Listar().Count == m && pc.Listar().All(x => x.Id != p.Id), "Eliminar un producto");
            if (!servidor)
                Verificar(new Clientes(new ClientesSql(BaseDatos.Local(archivo)), admin).Listar().Count == n,
                    "Segundo inicio sin duplicar la carga inicial");

            // Las pruebas visuales requieren un escritorio y se activan de forma explícita.
            ProbarPantallas(args, rc, rp, admin, operador, consulta);

            consulta.Cerrar();
            operador.Cerrar();
            admin.Cerrar();
            Esperar<UnauthorizedAccessException>(() => ca.Listar(), "Sesión cerrada sin permisos");
            Console.WriteLine($"Resultado: {total} comprobaciones correctas.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
        finally { Directory.Delete(dir, true); }
    }

    static partial void ProbarPantallas(string[] args, ClientesSql clientes, ProductosSql productos,
        Autorizacion admin, Autorizacion operador, Autorizacion consulta);
}

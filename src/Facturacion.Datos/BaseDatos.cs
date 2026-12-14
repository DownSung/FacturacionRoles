using System;
using System.Data.Common;
using System.IO;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Facturacion.Core;

namespace Facturacion.Datos;

public sealed class BaseDatos
{
    private readonly Func<DbConnection> conectar;
    public string Motor { get; }

    private BaseDatos(string motor, Func<DbConnection> conectar)
    {
        Motor = motor;
        this.conectar = conectar;
    }

    public static BaseDatos MariaDB(string cadena)
    {
        var opciones = new MySqlConnectionStringBuilder(cadena) { UseAffectedRows = false };
        if (!string.Equals(opciones.Database, "facturacion_roles", StringComparison.OrdinalIgnoreCase))
            throw new ReglaException("Selecciona la base de práctica facturacion_roles.");
        return new BaseDatos("MariaDB", () => new MySqlConnection(opciones.ConnectionString));
    }

    public static BaseDatos Local(string archivo)
    {
        var opciones = new SqliteConnectionStringBuilder
        {
            DataSource = archivo, ForeignKeys = true, Pooling = false, DefaultTimeout = 5
        };
        var db = new BaseDatos("SQLite", () => new SqliteConnection(opciones.ConnectionString));
        using var conexion = db.Abrir();
        using var tx = conexion.BeginTransaction();
        using var cmd = conexion.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "PRAGMA user_version";
        int version = Convert.ToInt32(cmd.ExecuteScalar());
        if (version == 0)
        {
            using var sql = typeof(BaseDatos).Assembly.GetManifestResourceStream("Facturacion.SQLite.sql");
            using var lector = new StreamReader(sql);
            cmd.CommandText = lector.ReadToEnd();
            cmd.ExecuteNonQuery();
        }
        else if (version != 1)
            throw new ReglaException("La versión del archivo local es incompatible.");
        tx.Commit();
        return db;
    }

    internal DbConnection Abrir()
    {
        var conexion = conectar();
        try { conexion.Open(); return conexion; }
        catch { conexion.Dispose(); throw; }
    }

    // Cada valor se envía como parámetro. Las sentencias son constantes de los repositorios.
    internal static DbCommand Comando(DbConnection conexion, string sql,
        params (string clave, object dato)[] parametros)
    {
        var cmd = conexion.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (clave, dato) in parametros)
        {
            var parametro = cmd.CreateParameter();
            parametro.ParameterName = clave;
            parametro.Value = dato;
            cmd.Parameters.Add(parametro);
        }
        return cmd;
    }

    internal void Cambiar(string sql, params (string, object)[] parametros)
    {
        using var conexion = Abrir();
        using var cmd = Comando(conexion, sql, parametros);
        try
        {
            if (cmd.ExecuteNonQuery() != 1)
                throw new ReglaException("El registro ya no existe. Actualiza el listado con F5.");
        }
        catch (SqliteException e) when (e.SqliteExtendedErrorCode == 2067) { throw Duplicado(); }
        catch (MySqlException e) when (e.Number == 1062) { throw Duplicado(); }
        catch (SqliteException e) when (e.SqliteExtendedErrorCode is 787 or 1811) { throw Relacion(); }
        catch (MySqlException e) when (e.Number is 1451 or 1452) { throw Relacion(); }
    }

    private static ReglaException Duplicado() =>
        new("Ya existe un registro con esa identificación o código.");
    private static ReglaException Relacion() =>
        new("Revisa la categoría o la relación con facturas. No se pueden borrar datos facturados.");
}

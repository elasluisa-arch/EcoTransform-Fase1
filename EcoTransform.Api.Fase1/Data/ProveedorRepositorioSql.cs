using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class ProveedorRepositorioSql : IProveedorRepositorio
{
    private const string Select = @"
        SELECT ProveedorId, OrganizacionId, Nombre, TipoIdentificacion,
               NumeroIdentificacion, Correo, Telefono, Direccion, Activo
        FROM abastecimiento.Proveedores";

    private readonly string _cadenaConexion;

    public ProveedorRepositorioSql(IConfiguration configuracion)
    {
        _cadenaConexion = configuracion.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");
    }

    public List<Proveedor> ObtenerActivos()
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(
            Select + " WHERE Activo = 1 ORDER BY Nombre, ProveedorId;", conexion);
        using var lector = comando.ExecuteReader();

        var resultado = new List<Proveedor>();
        while (lector.Read())
            resultado.Add(Mapear(lector));
        return resultado;
    }

    public Proveedor? BuscarActivoPorId(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(
            Select + " WHERE ProveedorId = @Id AND Activo = 1;", conexion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var lector = comando.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    }

    public int Agregar(Proveedor proveedor)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            INSERT INTO abastecimiento.Proveedores
                (OrganizacionId, Nombre, TipoIdentificacion, NumeroIdentificacion,
                 Correo, Telefono, Direccion)
            OUTPUT INSERTED.ProveedorId
            VALUES
                (@OrganizacionId, @Nombre, @TipoIdentificacion, @NumeroIdentificacion,
                 @Correo, @Telefono, @Direccion);", conexion);
        AgregarParametros(comando, proveedor);
        return (int)comando.ExecuteScalar()!;
    }

    public bool Guardar(Proveedor proveedor)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            UPDATE abastecimiento.Proveedores
            SET OrganizacionId = @OrganizacionId,
                Nombre = @Nombre,
                TipoIdentificacion = @TipoIdentificacion,
                NumeroIdentificacion = @NumeroIdentificacion,
                Correo = @Correo,
                Telefono = @Telefono,
                Direccion = @Direccion
            WHERE ProveedorId = @ProveedorId AND Activo = 1;", conexion);
        AgregarParametros(comando, proveedor);
        comando.Parameters.Add("@ProveedorId", SqlDbType.Int).Value = proveedor.ProveedorId;
        return comando.ExecuteNonQuery() == 1;
    }

    public bool Desactivar(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            UPDATE abastecimiento.Proveedores SET Activo = 0
            WHERE ProveedorId = @Id AND Activo = 1;", conexion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return comando.ExecuteNonQuery() == 1;
    }

    private SqlConnection Abrir()
    {
        var conexion = new SqlConnection(_cadenaConexion);
        try
        {
            conexion.Open();
            return conexion;
        }
        catch
        {
            conexion.Dispose();
            throw;
        }
    }

    private static void AgregarParametros(SqlCommand comando, Proveedor proveedor)
    {
        comando.Parameters.Add("@OrganizacionId", SqlDbType.Int).Value =
            (object?)proveedor.OrganizacionId ?? DBNull.Value;
        comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 150).Value = proveedor.Nombre;
        comando.Parameters.Add("@TipoIdentificacion", SqlDbType.NVarChar, 15).Value =
            proveedor.TipoIdentificacion;
        comando.Parameters.Add("@NumeroIdentificacion", SqlDbType.NVarChar, 20).Value =
            proveedor.NumeroIdentificacion;
        comando.Parameters.Add("@Correo", SqlDbType.NVarChar, 160).Value =
            (object?)proveedor.Correo ?? DBNull.Value;
        comando.Parameters.Add("@Telefono", SqlDbType.NVarChar, 30).Value =
            (object?)proveedor.Telefono ?? DBNull.Value;
        comando.Parameters.Add("@Direccion", SqlDbType.NVarChar, 250).Value =
            (object?)proveedor.Direccion ?? DBNull.Value;
    }

    private static Proveedor Mapear(SqlDataReader lector)
    {
        return new Proveedor
        {
            ProveedorId = lector.GetInt32(0),
            OrganizacionId = lector.IsDBNull(1) ? null : lector.GetInt32(1),
            Nombre = lector.GetString(2),
            TipoIdentificacion = lector.GetString(3),
            NumeroIdentificacion = lector.GetString(4),
            Correo = lector.IsDBNull(5) ? null : lector.GetString(5),
            Telefono = lector.IsDBNull(6) ? null : lector.GetString(6),
            Direccion = lector.IsDBNull(7) ? null : lector.GetString(7),
            Activo = lector.GetBoolean(8)
        };
    }
}
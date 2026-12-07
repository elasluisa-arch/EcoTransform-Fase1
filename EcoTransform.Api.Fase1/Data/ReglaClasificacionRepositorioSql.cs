using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class ReglaClasificacionRepositorioSql
    : IReglaClasificacionRepositorio
{
    private const string Select = @"
        SELECT ReglaId, MateriaPrimaId, Nombre, PurezaMinimaPct,
               ContaminacionMaximaPct, Activa
        FROM catalogo.ReglasClasificacion";

    private readonly string _cadena;

    public ReglaClasificacionRepositorioSql(IConfiguration config) =>
        _cadena = config.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException(
                "Falta la conexión EcoTransformDB.");

    public List<ReglaClasificacion> ObtenerActivas()
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(
            Select + " WHERE Activa=1 ORDER BY Nombre;", conexion);
        using var lector = comando.ExecuteReader();

        var lista = new List<ReglaClasificacion>();
        while (lector.Read())
            lista.Add(Mapear(lector));

        return lista;
    }

    public ReglaClasificacion? BuscarActivaPorId(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(
            Select + " WHERE ReglaId=@Id AND Activa=1;", conexion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var lector = comando.ExecuteReader();

        return lector.Read() ? Mapear(lector) : null;
    }

    public int Agregar(ReglaClasificacion regla)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            INSERT catalogo.ReglasClasificacion
                (MateriaPrimaId, Nombre, PurezaMinimaPct,
                 ContaminacionMaximaPct)
            OUTPUT INSERTED.ReglaId
            VALUES (@MateriaPrimaId, @Nombre, @Pureza, @Contaminacion);",
            conexion);

        AgregarParametros(comando, regla);
        return (int)comando.ExecuteScalar()!;
    }

    public ResultadoGuardarRegla Guardar(ReglaClasificacion regla)
    {
        using var conexion = Abrir();
        using var transaccion =
            conexion.BeginTransaction(IsolationLevel.Serializable);

        using var comando = new SqlCommand(@"
            IF NOT EXISTS (
                SELECT 1 FROM catalogo.ReglasClasificacion
                WITH (UPDLOCK, HOLDLOCK)
                WHERE ReglaId=@Id AND Activa=1
            )
                SELECT 0;
            ELSE IF EXISTS (
                SELECT 1 FROM operaciones.ClasificacionesLotes WITH (HOLDLOCK)
                WHERE ReglaId=@Id
            )
                SELECT 2;
            ELSE
            BEGIN
                UPDATE catalogo.ReglasClasificacion
                SET MateriaPrimaId=@MateriaPrimaId,
                    Nombre=@Nombre,
                    PurezaMinimaPct=@Pureza,
                    ContaminacionMaximaPct=@Contaminacion
                WHERE ReglaId=@Id AND Activa=1;
                SELECT 1;
            END;",
            conexion, transaccion);

        AgregarParametros(comando, regla);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = regla.ReglaId;

        var resultado = (ResultadoGuardarRegla)(int)comando.ExecuteScalar()!;
        transaccion.Commit();
        return resultado;
    }

    public bool Desactivar(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(
            @"UPDATE catalogo.ReglasClasificacion
              SET Activa=0
              WHERE ReglaId=@Id AND Activa=1;",
            conexion);

        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return comando.ExecuteNonQuery() == 1;
    }

    private SqlConnection Abrir()
    {
        var conexion = new SqlConnection(_cadena);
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

    private static void AgregarParametros(
        SqlCommand comando,
        ReglaClasificacion regla)
    {
        comando.Parameters.Add(
            "@MateriaPrimaId", SqlDbType.Int).Value = regla.MateriaPrimaId;
        comando.Parameters.Add(
            "@Nombre", SqlDbType.NVarChar, 100).Value = regla.Nombre;

        var pureza = comando.Parameters.Add("@Pureza", SqlDbType.Decimal);
        pureza.Precision = 5;
        pureza.Scale = 2;
        pureza.Value = regla.PurezaMinimaPct;

        var contaminacion =
            comando.Parameters.Add("@Contaminacion", SqlDbType.Decimal);
        contaminacion.Precision = 5;
        contaminacion.Scale = 2;
        contaminacion.Value = regla.ContaminacionMaximaPct;
    }

    private static ReglaClasificacion Mapear(SqlDataReader lector) => new()
    {
        ReglaId = lector.GetInt32(0),
        MateriaPrimaId = lector.GetInt32(1),
        Nombre = lector.GetString(2),
        PurezaMinimaPct = lector.GetDecimal(3),
        ContaminacionMaximaPct = lector.GetDecimal(4),
        Activa = lector.GetBoolean(5)
    };
}
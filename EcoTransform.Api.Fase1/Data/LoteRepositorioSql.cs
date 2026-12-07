using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class LoteRepositorioSql : ILoteRepositorio
{
    private const string Select = @"
        SELECT l.LoteId, l.RecepcionId, l.MateriaPrimaId, m.Nombre, l.CodigoLote,
               l.PesoInicialKg, l.PurezaObservadaPct, l.ContaminacionObservadaPct,
               l.EstadoClasificacion, l.FechaRegistroUtc
        FROM operaciones.Lotes l
        JOIN catalogo.MateriasPrimas m ON m.MateriaPrimaId = l.MateriaPrimaId";

    private readonly string _cadena;

    public LoteRepositorioSql(IConfiguration config) =>
        _cadena = config.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");

    public List<Lote> ObtenerTodos()
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(Select + " ORDER BY l.LoteId;", conexion);
        using var lector = comando.ExecuteReader();

        var lista = new List<Lote>();
        while (lector.Read()) lista.Add(Mapear(lector));
        return lista;
    }

    public Lote? Buscar(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(Select + " WHERE l.LoteId = @id;", conexion);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
        using var lector = comando.ExecuteReader();
        return lector.Read() ? Mapear(lector) : null;
    }

    public List<ClasificacionLote> ObtenerHistorial(int loteId)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            SELECT c.ClasificacionId, c.LoteId, c.ReglaId, r.Nombre, c.UsuarioId,
                   u.NombreCompleto, c.Decision, c.Motivo, c.FechaClasificacionUtc
            FROM operaciones.ClasificacionesLotes c
            JOIN seguridad.Usuarios u ON u.UsuarioId = c.UsuarioId
            LEFT JOIN catalogo.ReglasClasificacion r ON r.ReglaId = c.ReglaId
            WHERE c.LoteId = @id
            ORDER BY c.FechaClasificacionUtc DESC, c.ClasificacionId DESC;", conexion);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = loteId;
        using var lector = comando.ExecuteReader();

        var lista = new List<ClasificacionLote>();
        while (lector.Read())
        {
            lista.Add(new ClasificacionLote
            {
                ClasificacionId = lector.GetInt32(0),
                LoteId = lector.GetInt32(1),
                ReglaId = lector.IsDBNull(2) ? null : lector.GetInt32(2),
                Regla = lector.IsDBNull(3) ? null : lector.GetString(3),
                UsuarioId = lector.GetInt32(4),
                Usuario = lector.GetString(5),
                Decision = lector.GetString(6),
                Motivo = lector.IsDBNull(7) ? null : lector.GetString(7),
                FechaClasificacionUtc = lector.GetDateTime(8)
            });
        }
        return lista;
    }

    public ClasificacionLote RegistrarClasificacion(
        int loteId, int reglaId, int usuarioId, string decision, string motivo, string estadoLote)
    {
        using var conexion = Abrir();
        using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);

        using var insertar = new SqlCommand(@"
            INSERT operaciones.ClasificacionesLotes (LoteId, ReglaId, UsuarioId, Decision, Motivo)
            OUTPUT INSERTED.ClasificacionId, INSERTED.FechaClasificacionUtc
            VALUES (@lote, @regla, @usuario, @decision, @motivo);", conexion, transaccion);
        insertar.Parameters.Add("@lote", SqlDbType.Int).Value = loteId;
        insertar.Parameters.Add("@regla", SqlDbType.Int).Value = reglaId;
        insertar.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
        insertar.Parameters.Add("@decision", SqlDbType.NVarChar, 40).Value = decision;
        insertar.Parameters.Add("@motivo", SqlDbType.NVarChar, 600).Value = motivo;

        int clasificacionId;
        DateTime fecha;
        using (var lector = insertar.ExecuteReader())
        {
            lector.Read();
            clasificacionId = lector.GetInt32(0);
            fecha = lector.GetDateTime(1);
        }

        using var actualizar = new SqlCommand(
            "UPDATE operaciones.Lotes SET EstadoClasificacion = @estado WHERE LoteId = @lote;",
            conexion, transaccion);
        actualizar.Parameters.Add("@estado", SqlDbType.NVarChar, 60).Value = estadoLote;
        actualizar.Parameters.Add("@lote", SqlDbType.Int).Value = loteId;
        actualizar.ExecuteNonQuery();

        transaccion.Commit();

        return new ClasificacionLote
        {
            ClasificacionId = clasificacionId,
            LoteId = loteId,
            ReglaId = reglaId,
            UsuarioId = usuarioId,
            Decision = decision,
            Motivo = motivo,
            FechaClasificacionUtc = fecha
        };
    }

    private SqlConnection Abrir()
    {
        var conexion = new SqlConnection(_cadena);
        try { conexion.Open(); return conexion; }
        catch { conexion.Dispose(); throw; }
    }

    private static Lote Mapear(SqlDataReader lector) => new()
    {
        LoteId = lector.GetInt32(0),
        RecepcionId = lector.GetInt32(1),
        MateriaPrimaId = lector.GetInt32(2),
        MateriaPrima = lector.GetString(3),
        CodigoLote = lector.GetString(4),
        PesoInicialKg = lector.GetDecimal(5),
        PurezaObservadaPct = lector.IsDBNull(6) ? null : lector.GetDecimal(6),
        ContaminacionObservadaPct = lector.IsDBNull(7) ? null : lector.GetDecimal(7),
        EstadoClasificacion = lector.GetString(8),
        FechaRegistroUtc = lector.GetDateTime(9)
    };
}

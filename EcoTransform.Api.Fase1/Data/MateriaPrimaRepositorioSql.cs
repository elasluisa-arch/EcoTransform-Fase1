using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class MateriaPrimaRepositorioSql : IMateriaPrimaRepositorio
{
    private const string Select = @"
        SELECT MateriaPrimaId, Nombre, Tipo, Unidad, PurezaMinimaPct,
               ContaminacionMaximaPct, Activa
        FROM catalogo.MateriasPrimas";
    private readonly string _cadena;

    public MateriaPrimaRepositorioSql(IConfiguration config) =>
        _cadena = config.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");

    public List<MateriaPrima> ObtenerActivas()
    {
        using var c = Abrir();
        using var q = new SqlCommand(Select + " WHERE Activa=1 ORDER BY Nombre;", c);
        using var r = q.ExecuteReader();
        var lista = new List<MateriaPrima>();
        while (r.Read()) lista.Add(Mapear(r));
        return lista;
    }

    public MateriaPrima? BuscarActivaPorId(int id)
    {
        using var c = Abrir();
        using var q = new SqlCommand(Select + " WHERE MateriaPrimaId=@Id AND Activa=1;", c);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var r = q.ExecuteReader();
        return r.Read() ? Mapear(r) : null;
    }

    public int Agregar(MateriaPrima item)
    {
        using var c = Abrir();
        using var q = new SqlCommand(@"
            INSERT catalogo.MateriasPrimas
                (Nombre, Tipo, Unidad, PurezaMinimaPct, ContaminacionMaximaPct)
            OUTPUT INSERTED.MateriaPrimaId
            VALUES (@Nombre, @Tipo, @Unidad, @Pureza, @Contaminacion);", c);
        AgregarParametros(q, item);
        return (int)q.ExecuteScalar()!;
    }

    public bool Guardar(MateriaPrima item)
    {
        using var c = Abrir();
        using var q = new SqlCommand(@"
            UPDATE catalogo.MateriasPrimas
            SET Nombre=@Nombre, Tipo=@Tipo, Unidad=@Unidad,
                PurezaMinimaPct=@Pureza, ContaminacionMaximaPct=@Contaminacion
            WHERE MateriaPrimaId=@Id AND Activa=1;", c);
        AgregarParametros(q, item);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = item.MateriaPrimaId;
        return q.ExecuteNonQuery() == 1;
    }

    public bool Desactivar(int id)
    {
        using var c = Abrir();
        using var q = new SqlCommand(
            "UPDATE catalogo.MateriasPrimas SET Activa=0 WHERE MateriaPrimaId=@Id AND Activa=1;", c);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return q.ExecuteNonQuery() == 1;
    }

    private SqlConnection Abrir()
    {
        var c = new SqlConnection(_cadena);
        try { c.Open(); return c; }
        catch { c.Dispose(); throw; }
    }

    private static void AgregarParametros(SqlCommand q, MateriaPrima item)
    {
        q.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = item.Nombre;
        q.Parameters.Add("@Tipo", SqlDbType.NVarChar, 20).Value = item.Tipo;
        q.Parameters.Add("@Unidad", SqlDbType.NVarChar, 12).Value = item.Unidad;
        var pureza = q.Parameters.Add("@Pureza", SqlDbType.Decimal);
        pureza.Precision = 5; pureza.Scale = 2; pureza.Value = item.PurezaMinimaPct;
        var contaminacion = q.Parameters.Add("@Contaminacion", SqlDbType.Decimal);
        contaminacion.Precision = 5; contaminacion.Scale = 2;
        contaminacion.Value = item.ContaminacionMaximaPct;
    }

    private static MateriaPrima Mapear(SqlDataReader r) => new()
    {
        MateriaPrimaId = r.GetInt32(0),
        Nombre = r.GetString(1),
        Tipo = r.GetString(2),
        Unidad = r.GetString(3),
        PurezaMinimaPct = r.GetDecimal(4),
        ContaminacionMaximaPct = r.GetDecimal(5),
        Activa = r.GetBoolean(6)
    };
}
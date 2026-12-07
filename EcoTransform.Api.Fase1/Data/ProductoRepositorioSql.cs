using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class ProductoRepositorioSql : IProductoRepositorio
{
    private const string Select = @"
        SELECT ProductoId, MateriaPrimaId, Codigo, Nombre, Categoria, Unidad,
               PesoUnitarioKg, Estado, Activo
        FROM catalogo.Productos";
    private readonly string _cadena;

    public ProductoRepositorioSql(IConfiguration config) =>
        _cadena = config.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");

    public List<Producto> ObtenerActivos()
    {
        using var c = Abrir();
        using var q = new SqlCommand(Select + " WHERE Activo=1 ORDER BY Nombre;", c);
        using var r = q.ExecuteReader();
        var lista = new List<Producto>();
        while (r.Read()) lista.Add(Mapear(r));
        return lista;
    }

    public Producto? BuscarActivoPorId(int id)
    {
        using var c = Abrir();
        using var q = new SqlCommand(Select + " WHERE ProductoId=@Id AND Activo=1;", c);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var r = q.ExecuteReader();
        return r.Read() ? Mapear(r) : null;
    }

    public int Agregar(Producto p)
    {
        using var c = Abrir();
        using var q = new SqlCommand(@"
            INSERT catalogo.Productos
                (MateriaPrimaId, Codigo, Nombre, Categoria, Unidad, PesoUnitarioKg)
            OUTPUT INSERTED.ProductoId
            VALUES (@MateriaPrimaId, @Codigo, @Nombre, @Categoria, @Unidad, @Peso);", c);
        AgregarParametros(q, p);
        return (int)q.ExecuteScalar()!;
    }

    public bool Guardar(Producto p)
    {
        using var c = Abrir();
        using var q = new SqlCommand(@"
            UPDATE catalogo.Productos
            SET MateriaPrimaId=@MateriaPrimaId, Codigo=@Codigo, Nombre=@Nombre,
                Categoria=@Categoria, Unidad=@Unidad, PesoUnitarioKg=@Peso
            WHERE ProductoId=@Id AND Activo=1;", c);
        AgregarParametros(q, p);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = p.ProductoId;
        return q.ExecuteNonQuery() == 1;
    }

    public bool Desactivar(int id)
    {
        using var c = Abrir();
        using var q = new SqlCommand(
            "UPDATE catalogo.Productos SET Activo=0 WHERE ProductoId=@Id AND Activo=1;", c);
        q.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return q.ExecuteNonQuery() == 1;
    }

    private SqlConnection Abrir()
    {
        var c = new SqlConnection(_cadena);
        try { c.Open(); return c; }
        catch { c.Dispose(); throw; }
    }

    private static void AgregarParametros(SqlCommand q, Producto p)
    {
        q.Parameters.Add("@MateriaPrimaId", SqlDbType.Int).Value =
            (object?)p.MateriaPrimaId ?? DBNull.Value;
        q.Parameters.Add("@Codigo", SqlDbType.NVarChar, 40).Value = p.Codigo;
        q.Parameters.Add("@Nombre", SqlDbType.NVarChar, 120).Value = p.Nombre;
        q.Parameters.Add("@Categoria", SqlDbType.NVarChar, 80).Value = p.Categoria;
        q.Parameters.Add("@Unidad", SqlDbType.NVarChar, 20).Value = p.Unidad;
        var peso = q.Parameters.Add("@Peso", SqlDbType.Decimal);
        peso.Precision = 10;
        peso.Scale = 2;
        peso.Value = (object?)p.PesoUnitarioKg ?? DBNull.Value;
    }

    private static Producto Mapear(SqlDataReader r) => new()
    {
        ProductoId = r.GetInt32(0),
        MateriaPrimaId = r.IsDBNull(1) ? null : r.GetInt32(1),
        Codigo = r.GetString(2),
        Nombre = r.GetString(3),
        Categoria = r.GetString(4),
        Unidad = r.GetString(5),
        PesoUnitarioKg = r.IsDBNull(6) ? null : r.GetDecimal(6),
        Estado = r.GetString(7),
        Activo = r.GetBoolean(8)
    };
}
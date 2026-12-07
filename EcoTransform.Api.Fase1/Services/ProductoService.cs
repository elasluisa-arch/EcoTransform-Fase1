using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public class ProductoService
{
    private readonly IProductoRepositorio _repo;
    public ProductoService(IProductoRepositorio repo) => _repo = repo;

    public List<Producto> Listar() => _repo.ObtenerActivos();
    public Producto? Buscar(int id) => _repo.BuscarActivoPorId(id);

    public Producto Crear(ProductoRequest request)
    {
        var producto = CrearModelo(request);
        producto.ProductoId = _repo.Agregar(producto);
        return producto;
    }

    public Producto? Actualizar(int id, ProductoRequest request)
    {
        var producto = _repo.BuscarActivoPorId(id);
        if (producto is null) return null;
        Copiar(producto, request);
        return _repo.Guardar(producto) ? producto : null;
    }

    public bool Desactivar(int id) => _repo.Desactivar(id);

    private static Producto CrearModelo(ProductoRequest request)
    {
        var producto = new Producto();
        Copiar(producto, request);
        producto.Estado = "BORRADOR";
        producto.Activo = true;
        return producto;
    }

    private static void Copiar(Producto producto, ProductoRequest request)
    {
        producto.MateriaPrimaId = request.MateriaPrimaId;
        producto.Codigo = request.Codigo.Trim();
        producto.Nombre = request.Nombre.Trim();
        producto.Categoria = request.Categoria.Trim();
        producto.Unidad = request.Unidad.Trim();
        producto.PesoUnitarioKg = request.PesoUnitarioKg;
    }
}
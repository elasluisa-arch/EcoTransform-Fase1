using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public interface IProductoRepositorio
{
    List<Producto> ObtenerActivos();
    Producto? BuscarActivoPorId(int id);
    int Agregar(Producto producto);
    bool Guardar(Producto producto);
    bool Desactivar(int id);
}
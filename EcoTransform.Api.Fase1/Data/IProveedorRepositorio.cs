using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public interface IProveedorRepositorio

{
    List<Proveedor> ObtenerActivos();
    Proveedor? BuscarActivoPorId(int id);
    int Agregar(Proveedor proveedor);
    bool Guardar(Proveedor proveedor);
    bool Desactivar(int id);
}

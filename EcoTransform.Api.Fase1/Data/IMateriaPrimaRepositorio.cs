using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public interface IMateriaPrimaRepositorio
{
    List<MateriaPrima> ObtenerActivas();
    MateriaPrima? BuscarActivaPorId(int id);
    int Agregar(MateriaPrima item);
    bool Guardar(MateriaPrima item);
    bool Desactivar(int id);
}
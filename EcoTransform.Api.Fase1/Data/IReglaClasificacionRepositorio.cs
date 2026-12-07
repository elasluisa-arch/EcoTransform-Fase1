using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public enum ResultadoGuardarRegla
{
    NoEncontrada,
    Guardada,
    EnUso
}

public interface IReglaClasificacionRepositorio
{
    List<ReglaClasificacion> ObtenerActivas();
    ReglaClasificacion? BuscarActivaPorId(int id);
    int Agregar(ReglaClasificacion regla);
    ResultadoGuardarRegla Guardar(ReglaClasificacion regla);
    bool Desactivar(int id);
}
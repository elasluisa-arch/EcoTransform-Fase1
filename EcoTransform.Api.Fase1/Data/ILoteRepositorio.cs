using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public interface ILoteRepositorio
{
    List<Lote> ObtenerTodos();
    Lote? Buscar(int id);
    List<ClasificacionLote> ObtenerHistorial(int loteId);

    /// <summary>Guarda la clasificación y actualiza el estado del lote en una sola transacción.</summary>
    ClasificacionLote RegistrarClasificacion(
        int loteId, int reglaId, int usuarioId, string decision, string motivo, string estadoLote);
}

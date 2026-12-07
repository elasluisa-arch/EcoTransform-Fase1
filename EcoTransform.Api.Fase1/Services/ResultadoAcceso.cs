using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public record ResultadoAcceso(Usuario? Usuario, DateTime? BloqueadoHastaUtc)
{
    public static ResultadoAcceso Fallido { get; } = new(null, null);
}

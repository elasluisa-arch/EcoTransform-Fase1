using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class CambiarClaveRequest
{
    [Required]
    public string ClaveActual { get; set; } = string.Empty;

    [Required, ClaveSegura]
    public string ClaveNueva { get; set; } = string.Empty;
}

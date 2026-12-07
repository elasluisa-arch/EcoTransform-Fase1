using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class RestablecerClaveRequest
{
    [Required, StringLength(2000)]
    public string Token { get; set; } = string.Empty;

    [Required, ClaveSegura]
    public string ClaveNueva { get; set; } = string.Empty;
}

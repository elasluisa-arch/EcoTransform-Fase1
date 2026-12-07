using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class ActualizarUsuarioRequest
{
    [Required, MinLength(3)]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required]
    public string CodigoPerfil { get; set; } = string.Empty;

    public string? Organizacion { get; set; }
    public bool Activo { get; set; }
}

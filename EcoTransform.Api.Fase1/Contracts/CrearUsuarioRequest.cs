using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class CrearUsuarioRequest
{
    [Required, MinLength(3)]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Correo { get; set; } = string.Empty;

    [Required, ClaveSegura]
    public string Clave { get; set; } = string.Empty;

    [Required]
    public string CodigoPerfil { get; set; } = string.Empty;

    public string? Organizacion { get; set; }
}

namespace EcoTransform.Fase1.Api.Contracts;

public class UsuarioResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string CodigoPerfil { get; set; } = string.Empty;
    public string? Organizacion { get; set; }
    public bool Activo { get; set; }
}

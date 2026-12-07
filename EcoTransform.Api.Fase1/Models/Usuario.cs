namespace EcoTransform.Fase1.Api.Models;

public class Usuario
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string ClaveCifrada { get; set; } = string.Empty;
    public string CodigoPerfil { get; set; } = string.Empty;
    public string? Organizacion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime? BloqueadoHastaUtc { get; set; }
}

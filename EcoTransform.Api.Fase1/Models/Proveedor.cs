namespace EcoTransform.Fase1.Api.Models;

public class Proveedor
{
    public int ProveedorId { get; set; }
    public int? OrganizacionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TipoIdentificacion { get; set; } = string.Empty;
    public string NumeroIdentificacion { get; set; } = string.Empty;
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; } = true;
}
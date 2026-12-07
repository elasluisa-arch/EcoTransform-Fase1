using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class ProveedorRequest

{
    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(15)]
    public string TipoIdentificacion { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string NumeroIdentificacion { get; set; } = string.Empty;

    [EmailAddress, StringLength(160)]
    public string? Correo { get; set; }

    [StringLength(30)]
    public string? Telefono { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    [Range(1, int.MaxValue)]
    public int? OrganizacionId { get; set; }

}
using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class OlvideClaveRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Correo { get; set; } = string.Empty;
}

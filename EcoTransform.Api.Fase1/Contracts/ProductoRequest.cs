using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class ProductoRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int? MateriaPrimaId { get; set; }

    [Required, StringLength(40)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Categoria { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Unidad { get; set; } = string.Empty;

    [Range(typeof(decimal), "-99999999.99", "99999999.99")]
    public decimal? PesoUnitarioKg { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PesoUnitarioKg is decimal peso && decimal.Round(peso, 2) != peso)
            yield return new ValidationResult("El peso admite máximo dos decimales.",
                new[] { nameof(PesoUnitarioKg) });
    }
}
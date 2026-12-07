using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class MateriaPrimaRequest : IValidatableObject
{
    [Required, StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Tipo { get; set; } = string.Empty;

    [Required, StringLength(12)]
    public string Unidad { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "100")]
    public decimal PurezaMinimaPct { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal ContaminacionMaximaPct { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(PurezaMinimaPct, 2) != PurezaMinimaPct)
            yield return new ValidationResult("La pureza admite máximo dos decimales.",
                new[] { nameof(PurezaMinimaPct) });
        if (decimal.Round(ContaminacionMaximaPct, 2) != ContaminacionMaximaPct)
            yield return new ValidationResult("La contaminación admite máximo dos decimales.",
                new[] { nameof(ContaminacionMaximaPct) });
    }
}
using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ClaveSeguraAttribute : ValidationAttribute
{
    public const string Requisitos =
        "La clave debe tener entre 8 y 128 caracteres, con mayúscula, minúscula, número y símbolo.";

    public ClaveSeguraAttribute() : base(Requisitos)
    {
    }

    public override bool IsValid(object? value) => value is string clave && Cumple(clave);

    public static bool Cumple(string clave) =>
        clave.Length is >= 8 and <= 128
        && clave.Any(char.IsUpper)
        && clave.Any(char.IsLower)
        && clave.Any(char.IsDigit)
        && clave.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));
}

using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Fase1.Api.Contracts;

public class ClasificarLoteRequest
{
    [Range(1, int.MaxValue)]
    public int ReglaId { get; set; }
}

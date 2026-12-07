namespace EcoTransform.Fase1.Api.Models;

public class Producto
{
    public int ProductoId { get; set; }
    public int? MateriaPrimaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public decimal? PesoUnitarioKg { get; set; }
    public string Estado { get; set; } = "BORRADOR";
    public bool Activo { get; set; } = true;
}

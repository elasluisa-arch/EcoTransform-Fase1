namespace EcoTransform.Fase1.Api.Models;

public class MateriaPrima
{
    public int MateriaPrimaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public decimal PurezaMinimaPct { get; set; }
    public decimal ContaminacionMaximaPct { get; set; }
    public bool Activa { get; set; } = true;
}
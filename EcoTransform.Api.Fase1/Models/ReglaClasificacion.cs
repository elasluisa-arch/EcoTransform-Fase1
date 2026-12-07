namespace EcoTransform.Fase1.Api.Models;

public class ReglaClasificacion
{
    public int ReglaId { get; set; }
    public int MateriaPrimaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal PurezaMinimaPct { get; set; }
    public decimal ContaminacionMaximaPct { get; set; }
    public bool Activa { get; set; } = true;
}
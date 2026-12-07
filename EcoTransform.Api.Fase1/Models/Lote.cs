namespace EcoTransform.Fase1.Api.Models;

public class Lote
{
    public int LoteId { get; set; }
    public int RecepcionId { get; set; }
    public int MateriaPrimaId { get; set; }
    public string MateriaPrima { get; set; } = string.Empty;
    public string CodigoLote { get; set; } = string.Empty;
    public decimal PesoInicialKg { get; set; }
    public decimal? PurezaObservadaPct { get; set; }
    public decimal? ContaminacionObservadaPct { get; set; }
    public string EstadoClasificacion { get; set; } = string.Empty;
    public DateTime FechaRegistroUtc { get; set; }
}

public class ClasificacionLote
{
    public int ClasificacionId { get; set; }
    public int LoteId { get; set; }
    public int? ReglaId { get; set; }
    public string? Regla { get; set; }
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public DateTime FechaClasificacionUtc { get; set; }
}

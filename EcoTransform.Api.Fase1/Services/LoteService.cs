using System.Globalization;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public enum ResultadoClasificar
{
    Clasificado,
    LoteNoEncontrado,
    ReglaNoValida,
    ReglaDeOtraMateria,
    SinMediciones
}

public class LoteService
{
    public const string Aprobado = "Aprobado";
    public const string Rechazado = "Rechazado";

    private readonly ILoteRepositorio _lotes;
    private readonly IReglaClasificacionRepositorio _reglas;

    public LoteService(ILoteRepositorio lotes, IReglaClasificacionRepositorio reglas)
    {
        _lotes = lotes;
        _reglas = reglas;
    }

    public List<Lote> Listar() => _lotes.ObtenerTodos();

    public Lote? Buscar(int id) => _lotes.Buscar(id);

    public List<ClasificacionLote>? Historial(int id) =>
        _lotes.Buscar(id) is null ? null : _lotes.ObtenerHistorial(id);

    public (ResultadoClasificar resultado, ClasificacionLote? clasificacion) Clasificar(
        int loteId, int reglaId, int usuarioId)
    {
        var lote = _lotes.Buscar(loteId);
        if (lote is null) return (ResultadoClasificar.LoteNoEncontrado, null);

        var regla = _reglas.BuscarActivaPorId(reglaId);
        if (regla is null) return (ResultadoClasificar.ReglaNoValida, null);

        if (regla.MateriaPrimaId != lote.MateriaPrimaId)
            return (ResultadoClasificar.ReglaDeOtraMateria, null);

        if (lote.PurezaObservadaPct is null || lote.ContaminacionObservadaPct is null)
            return (ResultadoClasificar.SinMediciones, null);

        var (aprobado, motivo) = Evaluar(lote, regla);
        var clasificacion = _lotes.RegistrarClasificacion(
            lote.LoteId,
            regla.ReglaId,
            usuarioId,
            aprobado ? Aprobado : Rechazado,
            motivo,
            aprobado ? "APROBADO" : "RECHAZADO");

        return (ResultadoClasificar.Clasificado, clasificacion);
    }

    /// <summary>Aprueba si la pureza alcanza el mínimo y la contaminación no supera el máximo.</summary>
    public static (bool aprobado, string motivo) Evaluar(Lote lote, ReglaClasificacion regla)
    {
        var pureza = lote.PurezaObservadaPct
            ?? throw new InvalidOperationException("El lote no tiene pureza observada.");
        var contaminacion = lote.ContaminacionObservadaPct
            ?? throw new InvalidOperationException("El lote no tiene contaminación observada.");

        var fallas = new List<string>();
        if (pureza < regla.PurezaMinimaPct)
            fallas.Add($"pureza {Pct(pureza)} por debajo del mínimo {Pct(regla.PurezaMinimaPct)}");
        if (contaminacion > regla.ContaminacionMaximaPct)
            fallas.Add($"contaminación {Pct(contaminacion)} por encima del máximo {Pct(regla.ContaminacionMaximaPct)}");

        var motivo = fallas.Count == 0
            ? $"Cumple la regla '{regla.Nombre}': pureza {Pct(pureza)} (mín. {Pct(regla.PurezaMinimaPct)}), " +
              $"contaminación {Pct(contaminacion)} (máx. {Pct(regla.ContaminacionMaximaPct)})."
            : $"No cumple la regla '{regla.Nombre}': {string.Join("; ", fallas)}.";

        return (fallas.Count == 0, motivo.Length <= 600 ? motivo : motivo[..600]);
    }

    private static string Pct(decimal valor) =>
        valor.ToString("0.00", CultureInfo.InvariantCulture) + "%";
}

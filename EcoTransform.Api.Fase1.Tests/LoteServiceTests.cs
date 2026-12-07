using EcoTransform.Api.Fase1.Tests.Support;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;

namespace EcoTransform.Api.Fase1.Tests;

public class LoteServiceTests
{
    private static Lote Lote(decimal? pureza, decimal? contaminacion, int materiaId = 1) => new()
    {
        LoteId = 1, MateriaPrimaId = materiaId, CodigoLote = "L-1", PesoInicialKg = 100m,
        PurezaObservadaPct = pureza, ContaminacionObservadaPct = contaminacion,
        EstadoClasificacion = "PENDIENTE"
    };

    private static readonly ReglaClasificacion Regla = new()
    {
        ReglaId = 1, MateriaPrimaId = 1, Nombre = "Regla", PurezaMinimaPct = 95m,
        ContaminacionMaximaPct = 5m
    };

    [Fact]
    public void Aprueba_si_cumple_pureza_y_contaminacion()
    {
        var (aprobado, motivo) = LoteService.Evaluar(Lote(96.5m, 3.5m), Regla);

        Assert.True(aprobado);
        Assert.Contains("Cumple", motivo);
    }

    [Fact]
    public void Aprueba_justo_en_los_limites()
    {
        Assert.True(LoteService.Evaluar(Lote(95m, 5m), Regla).aprobado);
    }

    [Fact]
    public void Rechaza_si_la_pureza_es_menor_al_minimo()
    {
        var (aprobado, motivo) = LoteService.Evaluar(Lote(94.99m, 3m), Regla);

        Assert.False(aprobado);
        Assert.Contains("pureza", motivo);
        Assert.DoesNotContain("contaminación", motivo);
    }

    [Fact]
    public void Rechaza_si_la_contaminacion_supera_el_maximo()
    {
        var (aprobado, motivo) = LoteService.Evaluar(Lote(99m, 5.01m), Regla);

        Assert.False(aprobado);
        Assert.Contains("contaminación", motivo);
    }

    [Fact]
    public void Informa_las_dos_causas_si_fallan_ambas()
    {
        var (aprobado, motivo) = LoteService.Evaluar(Lote(80m, 20m), Regla);

        Assert.False(aprobado);
        Assert.Contains("pureza", motivo);
        Assert.Contains("contaminación", motivo);
    }

    private static (LoteService servicio, LoteRepositorioFalso lotes) Crear()
    {
        var lotes = new LoteRepositorioFalso();
        return (new LoteService(lotes, new ReglaRepositorioFalso()), lotes);
    }

    [Fact]
    public void Clasificar_guarda_la_decision_y_actualiza_el_estado_del_lote()
    {
        var (servicio, lotes) = Crear();

        var (resultado, clasificacion) = servicio.Clasificar(1, reglaId: 1, usuarioId: 3);

        Assert.Equal(ResultadoClasificar.Clasificado, resultado);
        Assert.Equal("Aprobado", clasificacion!.Decision);
        Assert.Equal(3, clasificacion.UsuarioId);
        Assert.Equal("APROBADO", lotes.Buscar(1)!.EstadoClasificacion);
        Assert.Single(servicio.Historial(1)!);
    }

    [Fact]
    public void Clasificar_con_una_regla_mas_estricta_rechaza_el_lote()
    {
        var (servicio, lotes) = Crear();

        var (_, clasificacion) = servicio.Clasificar(1, reglaId: 3, usuarioId: 3);

        Assert.Equal("Rechazado", clasificacion!.Decision);
        Assert.Equal("RECHAZADO", lotes.Buscar(1)!.EstadoClasificacion);
    }

    [Fact]
    public void Reclasificar_conserva_el_historial()
    {
        var (servicio, _) = Crear();

        servicio.Clasificar(1, 1, 3);
        servicio.Clasificar(1, 3, 3);

        Assert.Equal(2, servicio.Historial(1)!.Count);
    }

    [Fact]
    public void Clasificar_un_lote_inexistente_devuelve_no_encontrado()
    {
        var (servicio, _) = Crear();
        Assert.Equal(ResultadoClasificar.LoteNoEncontrado, servicio.Clasificar(99, 1, 3).resultado);
    }

    [Fact]
    public void Clasificar_con_regla_inexistente_o_inactiva_se_rechaza()
    {
        var (servicio, _) = Crear();
        Assert.Equal(ResultadoClasificar.ReglaNoValida, servicio.Clasificar(1, 99, 3).resultado);
    }

    [Fact]
    public void Clasificar_con_regla_de_otra_materia_prima_se_rechaza()
    {
        var (servicio, lotes) = Crear();

        Assert.Equal(ResultadoClasificar.ReglaDeOtraMateria, servicio.Clasificar(1, 2, 3).resultado);
        Assert.Equal("PENDIENTE", lotes.Buscar(1)!.EstadoClasificacion);
    }

    [Fact]
    public void Clasificar_un_lote_sin_mediciones_se_rechaza()
    {
        var (servicio, lotes) = Crear();

        Assert.Equal(ResultadoClasificar.SinMediciones, servicio.Clasificar(2, 1, 3).resultado);
        Assert.Empty(lotes.Clasificaciones);
    }

    [Fact]
    public void El_historial_de_un_lote_inexistente_es_nulo()
    {
        var (servicio, _) = Crear();
        Assert.Null(servicio.Historial(99));
    }
}

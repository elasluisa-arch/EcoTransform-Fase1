using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public class ReglaClasificacionService
{
    private readonly IReglaClasificacionRepositorio _repo;

    public ReglaClasificacionService(
        IReglaClasificacionRepositorio repo)
    {
        _repo = repo;
    }

    public List<ReglaClasificacion> Listar() =>
        _repo.ObtenerActivas();

    public ReglaClasificacion? Buscar(int id) =>
        _repo.BuscarActivaPorId(id);

    public ReglaClasificacion Crear(ReglaClasificacionRequest request)
    {
        var regla = CrearModelo(request);
        regla.ReglaId = _repo.Agregar(regla);
        return regla;
    }

    public (
        ReglaClasificacion? regla,
        ResultadoGuardarRegla resultado
    ) Actualizar(int id, ReglaClasificacionRequest request)
    {
        var regla = _repo.BuscarActivaPorId(id);

        if (regla is null)
        {
            return (null, ResultadoGuardarRegla.NoEncontrada);
        }

        Copiar(regla, request);
        var resultado = _repo.Guardar(regla);

        return (
            resultado == ResultadoGuardarRegla.Guardada ? regla : null,
            resultado
        );
    }

    public bool Desactivar(int id) =>
        _repo.Desactivar(id);

    private static ReglaClasificacion CrearModelo(
        ReglaClasificacionRequest request)
    {
        var regla = new ReglaClasificacion();
        Copiar(regla, request);
        regla.Activa = true;
        return regla;
    }

    private static void Copiar(
        ReglaClasificacion regla,
        ReglaClasificacionRequest request)
    {
        regla.MateriaPrimaId = request.MateriaPrimaId;
        regla.Nombre = request.Nombre.Trim();
        regla.PurezaMinimaPct = request.PurezaMinimaPct;
        regla.ContaminacionMaximaPct =
            request.ContaminacionMaximaPct;
    }
}
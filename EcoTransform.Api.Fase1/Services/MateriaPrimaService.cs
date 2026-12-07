using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public class MateriaPrimaService
{
    private readonly IMateriaPrimaRepositorio _repo;
    public MateriaPrimaService(IMateriaPrimaRepositorio repo) => _repo = repo;

    public List<MateriaPrima> Listar() => _repo.ObtenerActivas();
    public MateriaPrima? Buscar(int id) => _repo.BuscarActivaPorId(id);

    public MateriaPrima Crear(MateriaPrimaRequest request)
    {
        var item = CrearModelo(request);
        item.MateriaPrimaId = _repo.Agregar(item);
        return item;
    }

    public MateriaPrima? Actualizar(int id, MateriaPrimaRequest request)
    {
        var item = _repo.BuscarActivaPorId(id);
        if (item is null) return null;
        Copiar(item, request);
        return _repo.Guardar(item) ? item : null;
    }

    public bool Desactivar(int id) => _repo.Desactivar(id);

    private static MateriaPrima CrearModelo(MateriaPrimaRequest request)
    {
        var item = new MateriaPrima();
        Copiar(item, request);
        item.Activa = true;
        return item;
    }

    private static void Copiar(MateriaPrima item, MateriaPrimaRequest request)
    {
        item.Nombre = request.Nombre.Trim();
        item.Tipo = request.Tipo.Trim();
        item.Unidad = request.Unidad.Trim();
        item.PurezaMinimaPct = request.PurezaMinimaPct;
        item.ContaminacionMaximaPct = request.ContaminacionMaximaPct;
    }
}
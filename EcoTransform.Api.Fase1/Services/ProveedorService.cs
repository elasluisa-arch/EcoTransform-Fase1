using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Services;

public class ProveedorService
{
    private readonly IProveedorRepositorio _repositorio;

    public ProveedorService(IProveedorRepositorio repositorio) =>
        _repositorio = repositorio;

    public List<Proveedor> Listar() => _repositorio.ObtenerActivos();

    public Proveedor? Buscar(int id) =>
        _repositorio.BuscarActivoPorId(id);

    public Proveedor Crear(ProveedorRequest solicitud)
    {
        var proveedor = new Proveedor { Activo = true };
        CopiarCampos(proveedor, solicitud);
        proveedor.ProveedorId = _repositorio.Agregar(proveedor);
        return proveedor;
    }

    public Proveedor? Actualizar(int id, ProveedorRequest solicitud)
    {
        var proveedor = _repositorio.BuscarActivoPorId(id);
        if (proveedor is null) return null;

        CopiarCampos(proveedor, solicitud);
        return _repositorio.Guardar(proveedor) ? proveedor : null;
    }

    public bool Desactivar(int id) =>
        _repositorio.Desactivar(id);

    private static void CopiarCampos(
        Proveedor proveedor,
        ProveedorRequest solicitud)
    {
        proveedor.OrganizacionId = solicitud.OrganizacionId;
        proveedor.Nombre = solicitud.Nombre.Trim();
        proveedor.TipoIdentificacion = solicitud.TipoIdentificacion.Trim();
        proveedor.NumeroIdentificacion =
            solicitud.NumeroIdentificacion.Trim();
        proveedor.Correo = NormalizarOpcional(solicitud.Correo);
        proveedor.Telefono = NormalizarOpcional(solicitud.Telefono);
        proveedor.Direccion = NormalizarOpcional(solicitud.Direccion);
    }

    private static string? NormalizarOpcional(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
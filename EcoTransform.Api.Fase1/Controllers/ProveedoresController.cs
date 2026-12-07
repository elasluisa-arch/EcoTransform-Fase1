using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/proveedores")]
public class ProveedoresController : ControllerBase
{
    private readonly ProveedorService _proveedores;
    private readonly ILogger<ProveedoresController> _logger;

    public ProveedoresController(
        ProveedorService proveedores,
        ILogger<ProveedoresController> logger)
    {
        _proveedores = proveedores;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "Proveedores.Leer")]
    public ActionResult<List<Proveedor>> Listar() => Ok(_proveedores.Listar());

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Proveedores.Leer")]
    public ActionResult<Proveedor> Buscar(int id)
    {
        var proveedor = _proveedores.Buscar(id);
        return proveedor is null ? NotFound() : Ok(proveedor);
    }

    [HttpPost]
    [Authorize(Policy = "Proveedores.Gestionar")]
    public ActionResult<Proveedor> Crear(ProveedorRequest solicitud)
    {
        try
        {
            var proveedor = _proveedores.Crear(solicitud);
            return CreatedAtAction(nameof(Buscar), new { id = proveedor.ProveedorId }, proveedor);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Proveedores.Gestionar")]
    public ActionResult<Proveedor> Actualizar(int id, ProveedorRequest solicitud)
    {
        try
        {
            var proveedor = _proveedores.Actualizar(id, solicitud);
            return proveedor is null ? NotFound() : Ok(proveedor);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Proveedores.Gestionar")]
    public IActionResult Desactivar(int id)
    {
        return _proveedores.Desactivar(id) ? NoContent() : NotFound();
    }

    private ActionResult<Proveedor> ErrorSql(SqlException ex)
    {
        if (ex.Number is 2601 or 2627)
            return Conflict(new { mensaje = "Ya existe un proveedor con ese número de identificación." });

        if (ex.Number == 547)
            return Conflict(new { mensaje = "La organización seleccionada no existe o no se puede usar." });

        _logger.LogError(ex, "Error SQL al guardar un proveedor.");
        return StatusCode(500, new { mensaje = "No se pudo guardar el proveedor." });
    }
}
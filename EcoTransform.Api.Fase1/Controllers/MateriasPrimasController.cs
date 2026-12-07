using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/materias-primas")]
public class MateriasPrimasController : ControllerBase
{
    private readonly MateriaPrimaService _service;
    private readonly ILogger<MateriasPrimasController> _logger;

    public MateriasPrimasController(
        MateriaPrimaService service,
        ILogger<MateriasPrimasController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet, Authorize(Policy = "Materiales.Leer")]
    public ActionResult<List<MateriaPrima>> Listar() =>
        Ok(_service.Listar());

    [HttpGet("{id:int}"), Authorize(Policy = "Materiales.Leer")]
    public ActionResult<MateriaPrima> Buscar(int id)
    {
        var item = _service.Buscar(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost, Authorize(Policy = "Materiales.Gestionar")]
    public ActionResult<MateriaPrima> Crear(MateriaPrimaRequest request)
    {
        try
        {
            var item = _service.Crear(request);
            return CreatedAtAction(
                nameof(Buscar), new { id = item.MateriaPrimaId }, item);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpPut("{id:int}"), Authorize(Policy = "Materiales.Gestionar")]
    public ActionResult<MateriaPrima> Actualizar(
        int id, MateriaPrimaRequest request)
    {
        try
        {
            var item = _service.Actualizar(id, request);
            return item is null ? NotFound() : Ok(item);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpDelete("{id:int}"), Authorize(Policy = "Materiales.Gestionar")]
    public IActionResult Desactivar(int id) =>
        _service.Desactivar(id) ? NoContent() : NotFound();

    private ActionResult<MateriaPrima> ErrorSql(SqlException ex)
    {
        if (ex.Number is 2601 or 2627 or 547)
        {
            return Conflict(new
            {
                mensaje = "La materia prima entra en conflicto con otros datos."
            });
        }

        _logger.LogError(ex, "Error SQL al guardar una materia prima.");
        return StatusCode(500, new
        {
            mensaje = "No se pudo guardar la materia prima."
        });
    }
}
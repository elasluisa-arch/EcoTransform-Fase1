using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/reglas-clasificacion")]
public class ReglasClasificacionController : ControllerBase
{
    private readonly ReglaClasificacionService _service;
    private readonly ILogger<ReglasClasificacionController> _logger;

    public ReglasClasificacionController(
        ReglaClasificacionService service,
        ILogger<ReglasClasificacionController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet, Authorize(Policy = "ReglasClasificacion.Leer")]
    public ActionResult<List<ReglaClasificacion>> Listar() =>
        Ok(_service.Listar());

    [HttpGet("{id:int}"), Authorize(Policy = "ReglasClasificacion.Leer")]
    public ActionResult<ReglaClasificacion> Buscar(int id)
    {
        var regla = _service.Buscar(id);
        return regla is null ? NotFound() : Ok(regla);
    }

    [HttpPost, Authorize(Policy = "ReglasClasificacion.Gestionar")]
    public ActionResult<ReglaClasificacion> Crear(
        ReglaClasificacionRequest request)
    {
        try
        {
            var regla = _service.Crear(request);
            return CreatedAtAction(
                nameof(Buscar), new { id = regla.ReglaId }, regla);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpPut("{id:int}"), Authorize(Policy = "ReglasClasificacion.Gestionar")]
    public ActionResult<ReglaClasificacion> Actualizar(
        int id, ReglaClasificacionRequest request)
    {
        try
        {
            var (regla, resultado) = _service.Actualizar(id, request);

            if (resultado == ResultadoGuardarRegla.EnUso)
            {
                return Conflict(new
                {
                    mensaje = "Esta regla ya fue utilizada. Crea una nueva para conservar el historial."
                });
            }

            return regla is null ? NotFound() : Ok(regla);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpDelete("{id:int}"), Authorize(Policy = "ReglasClasificacion.Gestionar")]
    public IActionResult Desactivar(int id) =>
        _service.Desactivar(id) ? NoContent() : NotFound();

    private ActionResult<ReglaClasificacion> ErrorSql(SqlException ex)
    {
        if (ex.Number == 547)
        {
            return Conflict(new
            {
                mensaje = "La materia prima referenciada no existe."
            });
        }

        _logger.LogError(ex, "Error SQL al guardar una regla de clasificación.");
        return StatusCode(500, new
        {
            mensaje = "No se pudo guardar la regla."
        });
    }
}
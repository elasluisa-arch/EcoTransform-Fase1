using System.Security.Claims;
using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/lotes")]
public class LotesController : ControllerBase
{
    private readonly LoteService _service;
    private readonly ILogger<LotesController> _logger;

    public LotesController(LoteService service, ILogger<LotesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet, Authorize(Policy = "Lotes.Leer")]
    public ActionResult<List<Lote>> Listar() => Ok(_service.Listar());

    [HttpGet("{id:int}"), Authorize(Policy = "Lotes.Leer")]
    public ActionResult<Lote> Buscar(int id)
    {
        var lote = _service.Buscar(id);
        return lote is null ? NotFound() : Ok(lote);
    }

    [HttpGet("{id:int}/clasificaciones"), Authorize(Policy = "Lotes.Leer")]
    public ActionResult<List<ClasificacionLote>> Historial(int id)
    {
        var historial = _service.Historial(id);
        return historial is null ? NotFound() : Ok(historial);
    }

    [HttpPost("{id:int}/clasificar"), Authorize(Policy = "ClasificacionLotes.Ejecutar")]
    public ActionResult<ClasificacionLote> Clasificar(int id, ClasificarLoteRequest solicitud)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        try
        {
            var (resultado, clasificacion) = _service.Clasificar(id, solicitud.ReglaId, usuarioId);

            return resultado switch
            {
                ResultadoClasificar.Clasificado => Created(
                    $"/api/lotes/{id}/clasificaciones", clasificacion),
                ResultadoClasificar.LoteNoEncontrado => NotFound(),
                ResultadoClasificar.ReglaNoValida => BadRequest(new
                {
                    mensaje = "La regla indicada no existe o está inactiva."
                }),
                ResultadoClasificar.ReglaDeOtraMateria => Conflict(new
                {
                    mensaje = "La regla no corresponde a la materia prima del lote."
                }),
                _ => UnprocessableEntity(new
                {
                    mensaje = "El lote no tiene mediciones de pureza y contaminación."
                })
            };
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Error SQL al clasificar el lote {LoteId}.", id);
            return StatusCode(500, new { mensaje = "No se pudo registrar la clasificación." });
        }
    }
}

using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController : ControllerBase
{
    private readonly ProductoService _service;
    private readonly ILogger<ProductosController> _logger;

    public ProductosController(
        ProductoService service,
        ILogger<ProductosController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet, Authorize(Policy = "Productos.Leer")]
    public ActionResult<List<Producto>> Listar()
    {
        if (User.IsInRole("CLI")) return Forbid();
        return Ok(_service.Listar());
    }

    [HttpGet("{id:int}"), Authorize(Policy = "Productos.Leer")]
    public ActionResult<Producto> Buscar(int id)
    {
        if (User.IsInRole("CLI")) return Forbid();

        var item = _service.Buscar(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost, Authorize(Policy = "Productos.Gestionar")]
    public ActionResult<Producto> Crear(ProductoRequest request)
    {
        try
        {
            var item = _service.Crear(request);
            return CreatedAtAction(
                nameof(Buscar), new { id = item.ProductoId }, item);
        }
        catch (SqlException ex)
        {
            return ErrorSql(ex);
        }
    }

    [HttpPut("{id:int}"), Authorize(Policy = "Productos.Gestionar")]
    public ActionResult<Producto> Actualizar(
        int id, ProductoRequest request)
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

    [HttpDelete("{id:int}"), Authorize(Policy = "Productos.Gestionar")]
    public IActionResult Desactivar(int id) =>
        _service.Desactivar(id) ? NoContent() : NotFound();

    private ActionResult<Producto> ErrorSql(SqlException ex)
    {
        if (ex.Number is 2601 or 2627)
        {
            return Conflict(new
            {
                mensaje = "El código del producto ya está registrado."
            });
        }

        if (ex.Number == 547)
        {
            return Conflict(new
            {
                mensaje = "La materia prima no existe o no puede asociarse."
            });
        }

        _logger.LogError(ex, "Error SQL al guardar un producto.");
        return StatusCode(500, new
        {
            mensaje = "No se pudo guardar el producto."
        });
    }
}
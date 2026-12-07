using System.Security.Claims;
using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = "ADM")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioService _usuarios;

    public UsuariosController(UsuarioService usuarios)
    {
        _usuarios = usuarios;
    }

    [HttpGet]
    public ActionResult<List<UsuarioResponse>> Listar()
    {
        return Ok(_usuarios.Listar());
    }

    [HttpGet("{id:int}")]
    public ActionResult<UsuarioResponse> Buscar(int id)
    {
        var usuario = _usuarios.Buscar(id);
        return usuario is null ? NotFound() : Ok(usuario);
    }

    [HttpPost]
    public ActionResult<UsuarioResponse> Crear(CrearUsuarioRequest solicitud)
    {
        try
        {
            var usuario = _usuarios.Crear(solicitud);

            if (usuario is null)
            {
                return Conflict(new
                {
                    mensaje = "El correo ya existe o el perfil no es válido."
                });
            }

            return CreatedAtAction(
                nameof(Buscar),
                new { id = usuario.Id },
                usuario);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { mensaje = "Ese correo ya está registrado." });
        }
    }

    [HttpPut("{id:int}")]
    public ActionResult<UsuarioResponse> Actualizar(
        int id,
        ActualizarUsuarioRequest solicitud)
    {
        var idTexto = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(idTexto, out var usuarioActualId))
        {
            return Unauthorized();
        }

        if (_usuarios.Buscar(id) is null)
        {
            return NotFound();
        }

        var usuario = _usuarios.Actualizar(id, usuarioActualId, solicitud);

        return usuario is null
            ? BadRequest(new
            {
                mensaje = "El perfil no es válido o no puedes quitarte tu acceso de administrador."
            })
            : Ok(usuario);
    }
}
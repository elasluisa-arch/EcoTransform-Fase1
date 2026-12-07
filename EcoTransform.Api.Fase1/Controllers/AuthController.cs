using System.Security.Claims;
using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTransform.Fase1.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UsuarioService _usuarios;
    private readonly TokenService _tokens;

    public AuthController(UsuarioService usuarios, TokenService tokens)
    {
        _usuarios = usuarios;
        _tokens = tokens;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<AuthResponse> IniciarSesion(LoginRequest solicitud)
    {
        var acceso = _usuarios.ValidarAcceso(solicitud.Correo, solicitud.Clave);
        if (acceso.BloqueadoHastaUtc is { } bloqueo)
        {
            var minutos = Math.Max(1, (int)Math.Ceiling((bloqueo - DateTime.UtcNow).TotalMinutes));
            return StatusCode(StatusCodes.Status423Locked, new
            {
                mensaje = $"Cuenta bloqueada por {UsuarioService.MaximoIntentosFallidos} intentos fallidos. " +
                          $"Intenta de nuevo en {minutos} minuto(s) o recupera tu contraseña."
            });
        }

        var usuario = acceso.Usuario;
        if (usuario is null)
        {
            return Unauthorized(new { mensaje = "Correo o clave incorrectos." });
        }

        var (token, expiraUtc) = _tokens.Crear(usuario);
        return Ok(new AuthResponse
        {
            AccessToken = token,
            ExpiraUtc = expiraUtc,
            Usuario = _usuarios.ConvertirRespuesta(usuario)
        });
    }

    [AllowAnonymous]
    [HttpPost("olvide-clave")]
    public IActionResult OlvideClave(OlvideClaveRequest solicitud)
    {
        _usuarios.SolicitarRecuperacion(solicitud.Correo);
        return Accepted(new
        {
            mensaje = "Si el correo está registrado, enviaremos un enlace para restablecer la contraseña."
        });
    }

    [AllowAnonymous]
    [HttpPost("restablecer-clave")]
    public IActionResult RestablecerClave(RestablecerClaveRequest solicitud)
    {
        return _usuarios.RestablecerClave(solicitud.Token, solicitud.ClaveNueva)
            ? NoContent()
            : BadRequest(new { mensaje = "El enlace no es válido o ya venció. Solicita uno nuevo." });
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<UsuarioResponse> VerMiPerfil()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var usuario = _usuarios.Buscar(id);
        return usuario is null ? NotFound() : Ok(usuario);
    }

    [Authorize]
    [HttpPost("cambiar-clave")]
    public IActionResult CambiarClave(CambiarClaveRequest solicitud)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var cambioRealizado = _usuarios.CambiarClave(id, solicitud.ClaveActual, solicitud.ClaveNueva);
        return cambioRealizado ? NoContent() : BadRequest(new { mensaje = "La clave actual no es correcta." });
    }
}

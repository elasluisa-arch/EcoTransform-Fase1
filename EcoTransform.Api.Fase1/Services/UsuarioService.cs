using EcoTransform.Fase1.Api.Contracts;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace EcoTransform.Fase1.Api.Services;

public class UsuarioService
{
    public const int MaximoIntentosFallidos = 3;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private readonly IUsuarioRepositorio _repositorio;
    private readonly IPasswordHasher<Usuario> _cifrador;
    private readonly TokenService _tokens;
    private readonly IEnvioCorreo _correo;
    private readonly IConfiguration _configuracion;
    private readonly ILogger<UsuarioService> _logger;

    public UsuarioService(
        IUsuarioRepositorio repositorio,
        IPasswordHasher<Usuario> cifrador,
        TokenService tokens,
        IEnvioCorreo correo,
        IConfiguration configuracion,
        ILogger<UsuarioService> logger)
    {
        _repositorio = repositorio;
        _cifrador = cifrador;
        _tokens = tokens;
        _correo = correo;
        _configuracion = configuracion;
        _logger = logger;
    }

    public List<UsuarioResponse> Listar()
    {
        return _repositorio.ObtenerTodos()
            .Select(ConvertirRespuesta)
            .ToList();
    }

    public UsuarioResponse? Buscar(int id)
    {
        var usuario = _repositorio.BuscarPorId(id);
        return usuario is null ? null : ConvertirRespuesta(usuario);
    }

    public ResultadoAcceso ValidarAcceso(string correo, string clave)
    {
        var usuario = _repositorio.BuscarPorCorreo(correo.Trim());

        if (usuario is null || !usuario.Activo)
        {
            return ResultadoAcceso.Fallido;
        }

        if (usuario.BloqueadoHastaUtc is { } bloqueo && bloqueo > DateTime.UtcNow)
        {
            return new ResultadoAcceso(null, bloqueo);
        }

        var resultado = _cifrador.VerifyHashedPassword(
            usuario,
            usuario.ClaveCifrada,
            clave);

        if (resultado == PasswordVerificationResult.Failed)
        {
            var nuevoBloqueo = _repositorio.RegistrarIntentoFallido(
                usuario.Id, MaximoIntentosFallidos, DuracionBloqueo);
            return new ResultadoAcceso(null, nuevoBloqueo);
        }

        _repositorio.ReiniciarIntentos(usuario.Id);
        return new ResultadoAcceso(usuario, null);
    }

    public void SolicitarRecuperacion(string correo)
    {
        var usuario = _repositorio.BuscarPorCorreo(correo.Trim());
        if (usuario is null || !usuario.Activo)
        {
            return;
        }

        var urlBase = (_configuracion["Recuperacion:UrlBase"] ?? "http://localhost:4200").TrimEnd('/');
        var enlace = $"{urlBase}/?token={Uri.EscapeDataString(_tokens.CrearTokenRecuperacion(usuario))}";
        var cuerpo =
            $"Hola {usuario.NombreCompleto},\n\n" +
            "Recibimos una solicitud para restablecer tu contraseña de EcoTransform.\n" +
            $"Usa este enlace (vence en {TokenService.MinutosRecuperacion} minutos y solo sirve una vez):\n{enlace}\n\n" +
            "Si no fuiste tú, ignora este mensaje.";

        try
        {
            _correo.Enviar(usuario.Correo, "Recuperación de contraseña - EcoTransform", cuerpo);
        }
        catch (Exception ex)
        {
            // No se informa al solicitante para no revelar si el correo existe.
            _logger.LogError(ex, "No se pudo enviar el correo de recuperación al usuario {UsuarioId}.", usuario.Id);
        }
    }

    public bool RestablecerClave(string token, string claveNueva)
    {
        var datos = _tokens.LeerTokenRecuperacion(token);
        if (datos is null)
        {
            return false;
        }

        var usuario = _repositorio.BuscarPorId(datos.Value.usuarioId);
        if (usuario is null
            || !usuario.Activo
            || !TokenService.HuellaCoincide(usuario, datos.Value.huella))
        {
            return false;
        }

        usuario.ClaveCifrada = _cifrador.HashPassword(usuario, claveNueva);
        _repositorio.Guardar(usuario);
        _repositorio.ReiniciarIntentos(usuario.Id);

        return true;
    }

    public UsuarioResponse? Crear(CrearUsuarioRequest solicitud)
    {
        if (_repositorio.BuscarPorCorreo(solicitud.Correo.Trim()) is not null
            || CatalogoPerfiles.Buscar(solicitud.CodigoPerfil) is null)
        {
            return null;
        }

        var usuario = new Usuario
        {
            NombreCompleto = solicitud.NombreCompleto.Trim(),
            Correo = solicitud.Correo.Trim().ToLowerInvariant(),
            CodigoPerfil = solicitud.CodigoPerfil.Trim().ToUpperInvariant(),
            Organizacion = solicitud.Organizacion?.Trim()
        };

        usuario.ClaveCifrada = _cifrador.HashPassword(
            usuario,
            solicitud.Clave);

        _repositorio.Agregar(usuario);

        return ConvertirRespuesta(usuario);
    }

    public UsuarioResponse? Actualizar(
        int id,
        int usuarioActualId,
        ActualizarUsuarioRequest solicitud)
    {
        var usuario = _repositorio.BuscarPorId(id);

        if (usuario is null
            || CatalogoPerfiles.Buscar(solicitud.CodigoPerfil) is null)
        {
            return null;
        }

        if (usuario.Id == usuarioActualId
            && (!solicitud.Activo
                || !string.Equals(
                    solicitud.CodigoPerfil,
                    "ADM",
                    StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        usuario.NombreCompleto = solicitud.NombreCompleto.Trim();
        usuario.CodigoPerfil = solicitud.CodigoPerfil.Trim().ToUpperInvariant();
        usuario.Organizacion = solicitud.Organizacion?.Trim();
        usuario.Activo = solicitud.Activo;

        _repositorio.Guardar(usuario);

        return ConvertirRespuesta(usuario);
    }

    public bool Desactivar(int id, int usuarioActualId)
    {
        var usuario = _repositorio.BuscarPorId(id);

        if (usuario is null || usuario.Id == usuarioActualId)
        {
            return false;
        }

        usuario.Activo = false;
        _repositorio.Guardar(usuario);

        return true;
    }

    public bool CambiarClave(int id, string claveActual, string claveNueva)
    {
        var usuario = _repositorio.BuscarPorId(id);

        if (usuario is null)
        {
            return false;
        }

        var resultado = _cifrador.VerifyHashedPassword(
            usuario,
            usuario.ClaveCifrada,
            claveActual);

        if (resultado == PasswordVerificationResult.Failed)
        {
            return false;
        }

        usuario.ClaveCifrada = _cifrador.HashPassword(usuario, claveNueva);
        _repositorio.Guardar(usuario);

        return true;
    }

    public UsuarioResponse ConvertirRespuesta(Usuario usuario)
    {
        return new UsuarioResponse
        {
            Id = usuario.Id,
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Correo,
            CodigoPerfil = usuario.CodigoPerfil,
            Organizacion = usuario.Organizacion,
            Activo = usuario.Activo
        };
    }
}
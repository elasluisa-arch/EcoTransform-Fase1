using EcoTransform.Api.Fase1.Tests.Support;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EcoTransform.Api.Fase1.Tests;

public class UsuarioServiceTests
{
    private const string Correo = "rec@ecotransform.local";
    private const string Clave = "EcoDev!2026#";

    private readonly UsuarioRepositorioMemoria _repositorio = new();
    private readonly CorreoFalso _correo = new();
    private readonly TokenService _tokens =
        new("clave-de-prueba-con-mas-de-treinta-y-dos-bytes-123456", "emisor", "publico");
    private readonly UsuarioService _servicio;

    public UsuarioServiceTests()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Recuperacion:UrlBase"] = "http://localhost:4200"
            })
            .Build();

        _servicio = new UsuarioService(
            _repositorio, new PasswordHasher<Usuario>(), _tokens, _correo,
            configuracion, NullLogger<UsuarioService>.Instance);
    }

    [Fact]
    public void Acceso_correcto_devuelve_el_usuario()
    {
        var resultado = _servicio.ValidarAcceso(Correo, Clave);

        Assert.NotNull(resultado.Usuario);
        Assert.Null(resultado.BloqueadoHastaUtc);
    }

    [Fact]
    public void Correo_inexistente_falla_sin_bloqueo()
    {
        var resultado = _servicio.ValidarAcceso("nadie@ecotransform.local", Clave);

        Assert.Null(resultado.Usuario);
        Assert.Null(resultado.BloqueadoHastaUtc);
    }

    [Fact]
    public void Los_dos_primeros_fallos_no_bloquean()
    {
        for (var i = 0; i < UsuarioService.MaximoIntentosFallidos - 1; i++)
        {
            var resultado = _servicio.ValidarAcceso(Correo, "incorrecta");
            Assert.Null(resultado.Usuario);
            Assert.Null(resultado.BloqueadoHastaUtc);
        }
    }

    [Fact]
    public void El_tercer_fallo_bloquea_la_cuenta_por_el_tiempo_configurado()
    {
        _servicio.ValidarAcceso(Correo, "mala1");
        _servicio.ValidarAcceso(Correo, "mala2");
        var tercero = _servicio.ValidarAcceso(Correo, "mala3");

        Assert.Null(tercero.Usuario);
        Assert.NotNull(tercero.BloqueadoHastaUtc);
        var restante = tercero.BloqueadoHastaUtc!.Value - DateTime.UtcNow;
        Assert.InRange(restante, UsuarioService.DuracionBloqueo - TimeSpan.FromMinutes(1),
            UsuarioService.DuracionBloqueo);
    }

    [Fact]
    public void Una_cuenta_bloqueada_rechaza_incluso_la_clave_correcta()
    {
        for (var i = 0; i < UsuarioService.MaximoIntentosFallidos; i++)
            _servicio.ValidarAcceso(Correo, "incorrecta");

        var resultado = _servicio.ValidarAcceso(Correo, Clave);

        Assert.Null(resultado.Usuario);
        Assert.NotNull(resultado.BloqueadoHastaUtc);
    }

    [Fact]
    public void Un_acceso_correcto_reinicia_el_contador()
    {
        _servicio.ValidarAcceso(Correo, "mala1");
        _servicio.ValidarAcceso(Correo, "mala2");
        Assert.NotNull(_servicio.ValidarAcceso(Correo, Clave).Usuario);

        _servicio.ValidarAcceso(Correo, "mala1");
        var resultado = _servicio.ValidarAcceso(Correo, "mala2");

        Assert.Null(resultado.BloqueadoHastaUtc);
    }

    [Fact]
    public void Al_vencer_el_bloqueo_se_puede_entrar_de_nuevo()
    {
        for (var i = 0; i < UsuarioService.MaximoIntentosFallidos; i++)
            _servicio.ValidarAcceso(Correo, "incorrecta");
        _repositorio.BuscarPorCorreo(Correo)!.BloqueadoHastaUtc = DateTime.UtcNow.AddMinutes(-1);

        Assert.NotNull(_servicio.ValidarAcceso(Correo, Clave).Usuario);
    }

    [Fact]
    public void Una_cuenta_inactiva_no_puede_entrar()
    {
        _repositorio.BuscarPorCorreo(Correo)!.Activo = false;

        Assert.Null(_servicio.ValidarAcceso(Correo, Clave).Usuario);
    }

    [Fact]
    public void Solicitar_recuperacion_envia_un_enlace_al_correo_registrado()
    {
        _servicio.SolicitarRecuperacion(Correo);

        var enviado = Assert.Single(_correo.Enviados);
        Assert.Equal(Correo, enviado.Destino);
        Assert.Contains("http://localhost:4200/?token=", enviado.Cuerpo);
        Assert.NotNull(_correo.UltimoToken());
    }

    [Fact]
    public void Solicitar_recuperacion_con_correo_desconocido_o_inactivo_no_envia_nada()
    {
        _servicio.SolicitarRecuperacion("nadie@ecotransform.local");
        _repositorio.BuscarPorCorreo(Correo)!.Activo = false;
        _servicio.SolicitarRecuperacion(Correo);

        Assert.Empty(_correo.Enviados);
    }

    [Fact]
    public void Restablecer_cambia_la_clave_y_desbloquea_la_cuenta()
    {
        for (var i = 0; i < UsuarioService.MaximoIntentosFallidos; i++)
            _servicio.ValidarAcceso(Correo, "incorrecta");
        _servicio.SolicitarRecuperacion(Correo);

        Assert.True(_servicio.RestablecerClave(_correo.UltimoToken()!, "Nueva#Clave2026"));

        Assert.Null(_servicio.ValidarAcceso(Correo, Clave).Usuario);
        Assert.NotNull(_servicio.ValidarAcceso(Correo, "Nueva#Clave2026").Usuario);
    }

    [Fact]
    public void El_enlace_de_recuperacion_solo_sirve_una_vez()
    {
        _servicio.SolicitarRecuperacion(Correo);
        var token = _correo.UltimoToken()!;

        Assert.True(_servicio.RestablecerClave(token, "Nueva#Clave2026"));
        Assert.False(_servicio.RestablecerClave(token, "Otra#Clave2026"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("no-es-un-token")]
    [InlineData("abc.def.ghi")]
    public void Un_token_invalido_no_restablece_nada(string token) =>
        Assert.False(_servicio.RestablecerClave(token, "Nueva#Clave2026"));

    [Fact]
    public void Un_token_de_acceso_no_sirve_para_recuperar_la_clave()
    {
        var usuario = _servicio.ValidarAcceso(Correo, Clave).Usuario!;
        var (tokenAcceso, _) = _tokens.Crear(usuario);

        Assert.False(_servicio.RestablecerClave(tokenAcceso, "Nueva#Clave2026"));
    }

    [Fact]
    public void Un_token_firmado_con_otra_clave_se_rechaza()
    {
        var otro = new TokenService("otra-clave-distinta-con-mas-de-treinta-y-dos-bytes", "emisor", "publico");
        var token = otro.CrearTokenRecuperacion(_repositorio.BuscarPorCorreo(Correo)!);

        Assert.False(_servicio.RestablecerClave(token, "Nueva#Clave2026"));
    }

    [Fact]
    public void Restablecer_no_funciona_si_la_cuenta_se_desactivo()
    {
        _servicio.SolicitarRecuperacion(Correo);
        _repositorio.BuscarPorCorreo(Correo)!.Activo = false;

        Assert.False(_servicio.RestablecerClave(_correo.UltimoToken()!, "Nueva#Clave2026"));
    }
}

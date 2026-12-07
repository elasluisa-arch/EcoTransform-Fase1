using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EcoTransform.Api.Fase1.Tests.Support;

namespace EcoTransform.Api.Fase1.Tests;

public class AuthApiTests
{
    private static Task<HttpResponseMessage> Login(HttpClient c, string correo, string clave) =>
        c.PostAsJsonAsync("/api/auth/login", new { correo, clave });

    [Fact]
    public async Task Login_correcto_devuelve_token_y_usuario()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        var respuesta = await Login(cliente, ApiFactory.Admin, ApiFactory.ClaveDemo);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("accessToken").GetString()));
        Assert.Equal("ADM", json.GetProperty("usuario").GetProperty("codigoPerfil").GetString());
    }

    [Fact]
    public async Task Login_con_clave_incorrecta_devuelve_401()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        var respuesta = await Login(cliente, ApiFactory.Admin, "incorrecta");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Tres_intentos_fallidos_bloquean_la_cuenta_con_423()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(cliente, ApiFactory.Recepcion, "mala1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(cliente, ApiFactory.Recepcion, "mala2")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await Login(cliente, ApiFactory.Recepcion, "mala3")).StatusCode);

        var conClaveCorrecta = await Login(cliente, ApiFactory.Recepcion, ApiFactory.ClaveDemo);
        Assert.Equal(HttpStatusCode.Locked, conClaveCorrecta.StatusCode);
        var json = await conClaveCorrecta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("bloqueada", json.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task El_bloqueo_de_una_cuenta_no_afecta_a_las_demas()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();
        for (var i = 0; i < 3; i++) await Login(cliente, ApiFactory.Recepcion, "mala");

        var respuesta = await Login(cliente, ApiFactory.Admin, ApiFactory.ClaveDemo);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task Olvide_clave_responde_igual_exista_o_no_el_correo()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        var existente = await cliente.PostAsJsonAsync("/api/auth/olvide-clave", new { correo = ApiFactory.Admin });
        var inexistente = await cliente.PostAsJsonAsync("/api/auth/olvide-clave", new { correo = "nadie@ecotransform.local" });

        Assert.Equal(HttpStatusCode.Accepted, existente.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, inexistente.StatusCode);
        Assert.Equal(await existente.Content.ReadAsStringAsync(), await inexistente.Content.ReadAsStringAsync());
        Assert.Single(api.Correo.Enviados);
    }

    [Fact]
    public async Task Olvide_clave_con_correo_mal_formado_devuelve_400()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/olvide-clave", new { correo = "no-es-correo" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Flujo_completo_recuperar_clave_desbloquea_y_permite_entrar_con_la_nueva()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();
        for (var i = 0; i < 3; i++) await Login(cliente, ApiFactory.Recepcion, "mala");

        await cliente.PostAsJsonAsync("/api/auth/olvide-clave", new { correo = ApiFactory.Recepcion });
        var token = api.Correo.UltimoToken();
        Assert.NotNull(token);

        var restablecer = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave",
            new { token, claveNueva = "Nueva#Clave2026" });
        Assert.Equal(HttpStatusCode.NoContent, restablecer.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Login(cliente, ApiFactory.Recepcion, ApiFactory.ClaveDemo)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await Login(cliente, ApiFactory.Recepcion, "Nueva#Clave2026")).StatusCode);

        var reuso = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave",
            new { token, claveNueva = "Otra#Clave2026" });
        Assert.Equal(HttpStatusCode.BadRequest, reuso.StatusCode);
    }

    [Theory]
    [InlineData("abcdefgh")]
    [InlineData("SinNumero!!")]
    [InlineData("Ab1!")]
    public async Task Restablecer_con_clave_debil_devuelve_400_y_no_cambia_nada(string claveDebil)
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();
        await cliente.PostAsJsonAsync("/api/auth/olvide-clave", new { correo = ApiFactory.Admin });

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave",
            new { token = api.Correo.UltimoToken(), claveNueva = claveDebil });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(cliente, ApiFactory.Admin, ApiFactory.ClaveDemo)).StatusCode);
    }

    [Fact]
    public async Task Restablecer_con_token_invalido_devuelve_400()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave",
            new { token = "abc.def.ghi", claveNueva = "Segura#2026a" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Cambiar_clave_exige_la_politica_de_clave_segura()
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(ApiFactory.Gestion);

        var debil = await cliente.PostAsJsonAsync("/api/auth/cambiar-clave",
            new { claveActual = ApiFactory.ClaveDemo, claveNueva = "sololetras" });
        var fuerte = await cliente.PostAsJsonAsync("/api/auth/cambiar-clave",
            new { claveActual = ApiFactory.ClaveDemo, claveNueva = "Nueva#Clave2026" });

        Assert.Equal(HttpStatusCode.BadRequest, debil.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, fuerte.StatusCode);
    }

    [Fact]
    public async Task Me_devuelve_el_perfil_del_usuario_autenticado()
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(ApiFactory.Cliente);

        var json = await cliente.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal("CLI", json.GetProperty("codigoPerfil").GetString());
    }
}

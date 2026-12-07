using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EcoTransform.Api.Fase1.Tests.Support;
using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Api.Fase1.Tests;

public class PermisosApiTests
{
    [Theory]
    [InlineData("/api/proveedores")]
    [InlineData("/api/materias-primas")]
    [InlineData("/api/productos")]
    [InlineData("/api/reglas-clasificacion")]
    [InlineData("/api/lotes")]
    [InlineData("/api/usuarios")]
    [InlineData("/api/auth/me")]
    public async Task Sin_token_los_endpoints_protegidos_devuelven_401(string ruta)
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task Un_token_manipulado_se_rechaza()
    {
        using var api = new ApiFactory();
        using var cliente = api.CreateClient();
        var token = await api.TokenAsync(ApiFactory.Cliente);
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token[..^3] + "abc");

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Cliente_no_puede_gestionar_proveedores()
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(ApiFactory.Cliente);

        var respuesta = await cliente.PostAsJsonAsync("/api/proveedores", new { nombre = "X" });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.Recepcion)]
    [InlineData(ApiFactory.Gestion)]
    [InlineData(ApiFactory.Cliente)]
    public async Task Solo_el_administrador_accede_a_usuarios(string correo)
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(correo);

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task El_administrador_lista_usuarios()
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(ApiFactory.Admin);

        var usuarios = await cliente.GetFromJsonAsync<JsonElement>("/api/usuarios");

        Assert.Equal(5, usuarios.GetArrayLength());
    }

    [Fact]
    public async Task Crear_usuario_con_clave_debil_devuelve_400()
    {
        using var api = new ApiFactory();
        using var cliente = await api.ClienteAutenticadoAsync(ApiFactory.Admin);

        var respuesta = await cliente.PostAsJsonAsync("/api/usuarios", NuevoUsuario("12345678"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Crear_usuario_con_clave_segura_y_entrar_con_el()
    {
        using var api = new ApiFactory();
        using var admin = await api.ClienteAutenticadoAsync(ApiFactory.Admin);

        var creado = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario("Segura#2026a"));
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);

        var duplicado = await admin.PostAsJsonAsync("/api/usuarios", NuevoUsuario("Segura#2026a"));
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);

        Assert.False(string.IsNullOrEmpty(await api.TokenAsync("nuevo@ecotransform.local", "Segura#2026a")));
    }

    private static object NuevoUsuario(string clave) => new
    {
        nombreCompleto = "Usuario Nuevo",
        correo = "nuevo@ecotransform.local",
        clave,
        codigoPerfil = "CLI"
    };

    [Fact]
    public async Task Recepcion_y_gestion_pueden_consultar_lotes_pero_cliente_no()
    {
        using var api = new ApiFactory();

        using var rec = await api.ClienteAutenticadoAsync(ApiFactory.Recepcion);
        using var ges = await api.ClienteAutenticadoAsync(ApiFactory.Gestion);
        using var cli = await api.ClienteAutenticadoAsync(ApiFactory.Cliente);

        Assert.Equal(HttpStatusCode.OK, (await rec.GetAsync("/api/lotes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ges.GetAsync("/api/lotes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cli.GetAsync("/api/lotes")).StatusCode);
    }

    [Fact]
    public async Task Recepcion_clasifica_un_lote_y_queda_en_el_historial()
    {
        using var api = new ApiFactory();
        using var rec = await api.ClienteAutenticadoAsync(ApiFactory.Recepcion);

        var respuesta = await rec.PostAsJsonAsync("/api/lotes/1/clasificar", new { reglaId = 1 });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var clasificacion = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Aprobado", clasificacion.GetProperty("decision").GetString());

        var historial = await rec.GetFromJsonAsync<JsonElement>("/api/lotes/1/clasificaciones");
        Assert.Equal(1, historial.GetArrayLength());

        var lote = await rec.GetFromJsonAsync<Lote>("/api/lotes/1", new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal("APROBADO", lote!.EstadoClasificacion);
    }

    [Fact]
    public async Task Gestion_puede_ver_pero_no_ejecutar_la_clasificacion()
    {
        using var api = new ApiFactory();
        using var ges = await api.ClienteAutenticadoAsync(ApiFactory.Gestion);

        var respuesta = await ges.PostAsJsonAsync("/api/lotes/1/clasificar", new { reglaId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Empty(api.Lotes.Clasificaciones);
    }

    [Theory]
    [InlineData(99, 1, HttpStatusCode.NotFound)]          // lote inexistente
    [InlineData(1, 99, HttpStatusCode.BadRequest)]        // regla inexistente
    [InlineData(1, 2, HttpStatusCode.Conflict)]           // regla de otra materia prima
    [InlineData(2, 1, HttpStatusCode.UnprocessableEntity)] // lote sin mediciones
    [InlineData(1, 0, HttpStatusCode.BadRequest)]         // regla inválida
    public async Task Clasificar_valida_los_datos(int loteId, int reglaId, HttpStatusCode esperado)
    {
        using var api = new ApiFactory();
        using var rec = await api.ClienteAutenticadoAsync(ApiFactory.Recepcion);

        var respuesta = await rec.PostAsJsonAsync($"/api/lotes/{loteId}/clasificar", new { reglaId });

        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Empty(api.Lotes.Clasificaciones);
    }

    [Fact]
    public async Task El_historial_de_un_lote_inexistente_devuelve_404()
    {
        using var api = new ApiFactory();
        using var rec = await api.ClienteAutenticadoAsync(ApiFactory.Recepcion);

        Assert.Equal(HttpStatusCode.NotFound, (await rec.GetAsync("/api/lotes/99/clasificaciones")).StatusCode);
    }
}

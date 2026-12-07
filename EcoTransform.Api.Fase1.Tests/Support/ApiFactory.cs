using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EcoTransform.Api.Fase1.Tests.Support;

public class CorreoFalso : IEnvioCorreo
{
    public List<(string Destino, string Asunto, string Cuerpo)> Enviados { get; } = new();

    public void Enviar(string destino, string asunto, string cuerpo) =>
        Enviados.Add((destino, asunto, cuerpo));

    public string? UltimoToken()
    {
        var cuerpo = Enviados.LastOrDefault().Cuerpo;
        var inicio = cuerpo?.IndexOf("token=", StringComparison.Ordinal) ?? -1;
        if (inicio < 0) return null;

        var texto = cuerpo![(inicio + 6)..];
        var fin = texto.IndexOfAny(new[] { '\r', '\n', ' ' });
        return Uri.UnescapeDataString(fin < 0 ? texto : texto[..fin]);
    }
}

public class LoteRepositorioFalso : ILoteRepositorio
{
    public List<Lote> Lotes { get; } = new()
    {
        new Lote
        {
            LoteId = 1, RecepcionId = 1, MateriaPrimaId = 1, MateriaPrima = "Cobre Reciclado",
            CodigoLote = "LOTE-001", PesoInicialKg = 1000m, PurezaObservadaPct = 96.5m,
            ContaminacionObservadaPct = 3.5m, EstadoClasificacion = "PENDIENTE",
            FechaRegistroUtc = DateTime.UtcNow
        },
        new Lote
        {
            LoteId = 2, RecepcionId = 1, MateriaPrimaId = 1, MateriaPrima = "Cobre Reciclado",
            CodigoLote = "LOTE-002", PesoInicialKg = 500m, PurezaObservadaPct = null,
            ContaminacionObservadaPct = null, EstadoClasificacion = "PENDIENTE",
            FechaRegistroUtc = DateTime.UtcNow
        }
    };

    public List<ClasificacionLote> Clasificaciones { get; } = new();

    public List<Lote> ObtenerTodos() => Lotes;

    public Lote? Buscar(int id) => Lotes.FirstOrDefault(l => l.LoteId == id);

    public List<ClasificacionLote> ObtenerHistorial(int loteId) =>
        Clasificaciones.Where(c => c.LoteId == loteId).OrderByDescending(c => c.ClasificacionId).ToList();

    public ClasificacionLote RegistrarClasificacion(
        int loteId, int reglaId, int usuarioId, string decision, string motivo, string estadoLote)
    {
        var clasificacion = new ClasificacionLote
        {
            ClasificacionId = Clasificaciones.Count + 1,
            LoteId = loteId,
            ReglaId = reglaId,
            UsuarioId = usuarioId,
            Usuario = "Prueba",
            Decision = decision,
            Motivo = motivo,
            FechaClasificacionUtc = DateTime.UtcNow
        };
        Clasificaciones.Add(clasificacion);
        Lotes.First(l => l.LoteId == loteId).EstadoClasificacion = estadoLote;
        return clasificacion;
    }
}

public class ReglaRepositorioFalso : IReglaClasificacionRepositorio
{
    public List<ReglaClasificacion> Reglas { get; } = new()
    {
        new ReglaClasificacion
        {
            ReglaId = 1, MateriaPrimaId = 1, Nombre = "Regla Cobre",
            PurezaMinimaPct = 95m, ContaminacionMaximaPct = 5m
        },
        new ReglaClasificacion
        {
            ReglaId = 2, MateriaPrimaId = 2, Nombre = "Regla Plástico",
            PurezaMinimaPct = 90m, ContaminacionMaximaPct = 10m
        },
        new ReglaClasificacion
        {
            ReglaId = 3, MateriaPrimaId = 1, Nombre = "Regla Cobre estricta",
            PurezaMinimaPct = 99m, ContaminacionMaximaPct = 1m
        }
    };

    public List<ReglaClasificacion> ObtenerActivas() => Reglas.Where(r => r.Activa).ToList();

    public ReglaClasificacion? BuscarActivaPorId(int id) =>
        Reglas.FirstOrDefault(r => r.ReglaId == id && r.Activa);

    public int Agregar(ReglaClasificacion regla)
    {
        regla.ReglaId = Reglas.Max(r => r.ReglaId) + 1;
        Reglas.Add(regla);
        return regla.ReglaId;
    }

    public ResultadoGuardarRegla Guardar(ReglaClasificacion regla) => ResultadoGuardarRegla.Guardada;

    public bool Desactivar(int id)
    {
        var regla = BuscarActivaPorId(id);
        if (regla is null) return false;
        regla.Activa = false;
        return true;
    }
}

/// <summary>API real con repositorios en memoria: no necesita SQL Server ni SMTP.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public CorreoFalso Correo { get; } = new();
    public LoteRepositorioFalso Lotes { get; } = new();
    public UsuarioRepositorioMemoria Usuarios { get; } = new();

    public const string ClaveDemo = "EcoDev!2026#";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Seguridad:SincronizarPermisos", "false");

        builder.ConfigureServices(servicios =>
        {
            Reemplazar<IUsuarioRepositorio>(servicios, Usuarios);
            Reemplazar<IEnvioCorreo>(servicios, Correo);
            Reemplazar<ILoteRepositorio>(servicios, Lotes);
            Reemplazar<IReglaClasificacionRepositorio>(servicios, new ReglaRepositorioFalso());
        });
    }

    private static void Reemplazar<T>(IServiceCollection servicios, T instancia) where T : class
    {
        foreach (var descriptor in servicios.Where(s => s.ServiceType == typeof(T)).ToList())
            servicios.Remove(descriptor);
        servicios.AddSingleton(instancia);
    }

    public async Task<string> TokenAsync(string correo, string clave = ClaveDemo)
    {
        using var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login", new { correo, clave });
        respuesta.EnsureSuccessStatusCode();
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("accessToken").GetString()!;
    }

    public async Task<HttpClient> ClienteAutenticadoAsync(string correo)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await TokenAsync(correo));
        return cliente;
    }

    public const string Admin = "adm@ecotransform.local";
    public const string Recepcion = "rec@ecotransform.local";
    public const string Gestion = "ges@ecotransform.local";
    public const string Cliente = "cli@ecotransform.local";
}

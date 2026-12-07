using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EcoTransform.Fase1.Api.Data;
using EcoTransform.Fase1.Api.Models;
using EcoTransform.Fase1.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var claveJwt = builder.Configuration["Jwt:Clave"]
    ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
var emisorJwt = builder.Configuration["Jwt:Emisor"] ?? "EcoTransform.Fase1";
var publicoJwt = builder.Configuration["Jwt:Publico"] ?? "EcoTransform";

builder.Services.AddControllers();
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("EcoTransformWeb", politica => politica
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    opciones.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EcoTransform - Primera fase",
        Version = "v1",
        Description = "API sencilla para perfiles, usuarios y seguridad."
    });
    opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = new List<string>()
    });
});

builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorioSql>();
builder.Services.AddScoped<IProveedorRepositorio, ProveedorRepositorioSql>();
builder.Services.AddScoped<ProveedorService>();
builder.Services.AddScoped<IMateriaPrimaRepositorio, MateriaPrimaRepositorioSql>();
builder.Services.AddScoped<MateriaPrimaService>();
builder.Services.AddScoped<IProductoRepositorio, ProductoRepositorioSql>();
builder.Services.AddScoped<ProductoService>();
builder.Services.AddScoped<IReglaClasificacionRepositorio, ReglaClasificacionRepositorioSql>();
builder.Services.AddScoped<ReglaClasificacionService>();
builder.Services.AddScoped<ILoteRepositorio, LoteRepositorioSql>();
builder.Services.AddScoped<LoteService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddSingleton<TokenService>(_ =>
    new TokenService(claveJwt, emisorJwt, publicoJwt));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IEnvioCorreo, EnvioCorreo>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = emisorJwt,
            ValidateAudience = true,
            ValidAudience = publicoJwt,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        opciones.Events = new JwtBearerEvents
        {
            OnTokenValidated = contexto =>
            {
                var idTexto = contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var repositorio = contexto.HttpContext.RequestServices
                    .GetRequiredService<IUsuarioRepositorio>();
                var usuario = int.TryParse(idTexto, out var id)
                    ? repositorio.BuscarPorId(id)
                    : null;
                var perfilToken = contexto.Principal?.FindFirstValue(ClaimTypes.Role);

                if (usuario is null
                    || !usuario.Activo
                    || !string.Equals(usuario.CodigoPerfil, perfilToken, StringComparison.OrdinalIgnoreCase))
                {
                    contexto.Fail("La cuenta no existe, está inactiva o su perfil cambió.");
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(opciones =>
{
    opciones.AddPolicy("Proveedores.Leer", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Proveedores.Leer"));
    opciones.AddPolicy("Proveedores.Gestionar", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Proveedores.Gestionar"));
    opciones.AddPolicy("Materiales.Leer", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Materiales.Leer"));
    opciones.AddPolicy("Materiales.Gestionar", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Materiales.Gestionar"));
    opciones.AddPolicy("Productos.Leer", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Productos.Leer"));
    opciones.AddPolicy("Productos.Gestionar", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Productos.Gestionar"));
    opciones.AddPolicy("ReglasClasificacion.Leer", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "ReglasClasificacion.Leer"));
    opciones.AddPolicy("ReglasClasificacion.Gestionar", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "ReglasClasificacion.Gestionar"));
    opciones.AddPolicy("ClasificacionLotes.Ejecutar", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "ClasificacionLotes.Ejecutar"));
    opciones.AddPolicy("Lotes.Leer", p => p.RequireAuthenticatedUser()
        .RequireClaim("permiso", "Lotes.Leer"));
});
var app = builder.Build();

if (app.Configuration.GetValue("Seguridad:SincronizarPermisos", true)
    && app.Configuration.GetConnectionString("EcoTransformDB") is { } cadenaPermisos)
{
    SincronizadorPermisos.Sincronizar(cadenaPermisos, app.Logger);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    app.MapGet("/prueba-sql", async (IConfiguration configuracion) =>
    {
        var cadena = configuracion.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");

        await using var conexion = new SqlConnection(cadena);
        await conexion.OpenAsync();

        await using var comando = new SqlCommand(
            "SELECT COUNT(*) FROM seguridad.Roles", conexion);

        var cantidad = Convert.ToInt32(await comando.ExecuteScalarAsync());

        return Results.Ok(new { mensaje = "Conexión exitosa", roles = cantidad });
    });
}

app.UseCors("EcoTransformWeb");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }

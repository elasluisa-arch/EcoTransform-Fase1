using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EcoTransform.Fase1.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace EcoTransform.Fase1.Api.Services;

public class TokenService
{
    private readonly string _clave;
    private readonly string _emisor;
    private readonly string _publico;

    public TokenService(string clave, string emisor, string publico)
    {
        _clave = clave;
        _emisor = emisor;
        _publico = publico;
    }

    public (string token, DateTime expiraUtc) Crear(Usuario usuario)
    {
        var expiraUtc = DateTime.UtcNow.AddHours(1);
        var perfil = CatalogoPerfiles.Buscar(usuario.CodigoPerfil);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Email, usuario.Correo),
            new(ClaimTypes.Role, usuario.CodigoPerfil)
        };

        if (perfil is not null)
        {
            claims.AddRange(perfil.Permisos.Select(permiso => new Claim("permiso", permiso)));
        }

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_clave)),
            SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _emisor,
            audience: _publico,
            claims: claims,
            expires: expiraUtc,
            signingCredentials: credenciales);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expiraUtc);
    }

    // Audiencia propia: un token de acceso no sirve para recuperar y viceversa.
    private string PublicoRecuperacion => _publico + ".recuperacion";

    public const int MinutosRecuperacion = 30;

    public string CrearTokenRecuperacion(Usuario usuario)
    {
        var jwt = new JwtSecurityToken(
            issuer: _emisor,
            audience: PublicoRecuperacion,
            claims: new[]
            {
                new Claim("uid", usuario.Id.ToString()),
                new Claim("huella", Huella(usuario))
            },
            expires: DateTime.UtcNow.AddMinutes(MinutosRecuperacion),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_clave)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    public (int usuarioId, string huella)? LeerTokenRecuperacion(string token)
    {
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _emisor,
                ValidateAudience = true,
                ValidAudience = PublicoRecuperacion,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_clave)),
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            }, out _);

            var id = principal.FindFirstValue("uid");
            var huella = principal.FindFirstValue("huella");
            return int.TryParse(id, out var usuarioId) && !string.IsNullOrEmpty(huella)
                ? (usuarioId, huella)
                : null;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    // Cambia cuando se cambia la clave, así cada enlace de recuperación se puede usar una sola vez.
    public static string Huella(Usuario usuario) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(usuario.ClaveCifrada)));

    public static bool HuellaCoincide(Usuario usuario, string huella) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Huella(usuario)),
            Encoding.UTF8.GetBytes(huella));
}

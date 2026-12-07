using EcoTransform.Fase1.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace EcoTransform.Fase1.Api.Data;

public class UsuarioRepositorioMemoria : IUsuarioRepositorio
{
    private readonly List<Usuario> _usuarios = new List<Usuario>();
    private readonly Dictionary<int, int> _intentos = new();
    private readonly PasswordHasher<Usuario> _cifrador = new();

    public UsuarioRepositorioMemoria()
    {
        AgregarUsuarioDemo("Administrador", "adm@ecotransform.local", "ADM", "Planta EcoTransform Central");
        AgregarUsuarioDemo("Recepción", "rec@ecotransform.local", "REC", "Planta EcoTransform Central");
        AgregarUsuarioDemo("Ingeniería", "ing@ecotransform.local", "ING", "Planta EcoTransform Central");
        AgregarUsuarioDemo("Gestión ambiental", "ges@ecotransform.local", "GES", "Planta EcoTransform Central");
        AgregarUsuarioDemo("Cliente aliado", "cli@ecotransform.local", "CLI", "Aliado Municipal Verde S.A.");
    }

    public List<Usuario> ObtenerTodos()
    {
        return _usuarios;
    }

    public Usuario? BuscarPorId(int id)
    {
        return _usuarios.FirstOrDefault(usuario => usuario.Id == id);
    }

    public Usuario? BuscarPorCorreo(string correo)
    {
        return _usuarios.FirstOrDefault(usuario =>
            usuario.Correo.Equals(correo, StringComparison.OrdinalIgnoreCase));
    }

    public void Agregar(Usuario usuario)
    {
        usuario.Id = _usuarios.Count == 0 ? 1 : _usuarios.Max(u => u.Id) + 1;
        _usuarios.Add(usuario);
    }

    private void AgregarUsuarioDemo(string nombre, string correo, string perfil, string organizacion)
    {
        var usuario = new Usuario
        {
            NombreCompleto = nombre,
            Correo = correo,
            CodigoPerfil = perfil,
            Organizacion = organizacion
        };

        usuario.ClaveCifrada = _cifrador.HashPassword(usuario, "EcoDev!2026#");
        Agregar(usuario);
    }

    public void Guardar(Usuario usuario)
    {
        // En memoria, los cambios ya están en el objeto de la lista.
    }

    public DateTime? RegistrarIntentoFallido(int id, int maximoIntentos, TimeSpan duracionBloqueo)
    {
        var usuario = BuscarPorId(id);
        if (usuario is null) return null;

        var intentos = _intentos.GetValueOrDefault(id) + 1;
        if (intentos < maximoIntentos)
        {
            _intentos[id] = intentos;
            return null;
        }

        _intentos[id] = 0;
        usuario.BloqueadoHastaUtc = DateTime.UtcNow.Add(duracionBloqueo);
        return usuario.BloqueadoHastaUtc;
    }

    public void ReiniciarIntentos(int id)
    {
        _intentos.Remove(id);
        var usuario = BuscarPorId(id);
        if (usuario is not null) usuario.BloqueadoHastaUtc = null;
    }
}

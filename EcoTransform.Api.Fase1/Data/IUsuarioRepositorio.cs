using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Fase1.Api.Data;

public interface IUsuarioRepositorio
{
    List<Usuario> ObtenerTodos();
    Usuario? BuscarPorId(int id);
    Usuario? BuscarPorCorreo(string correo);
    void Agregar(Usuario usuario);  
    void Guardar(Usuario usuario);

    /// <summary>Suma un intento fallido; devuelve la fecha de fin del bloqueo si la cuenta quedó bloqueada.</summary>
    DateTime? RegistrarIntentoFallido(int id, int maximoIntentos, TimeSpan duracionBloqueo);

    void ReiniciarIntentos(int id);
}

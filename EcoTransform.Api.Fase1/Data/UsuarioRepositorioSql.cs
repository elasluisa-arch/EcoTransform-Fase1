using System.Data;
using System.Runtime.CompilerServices;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

public class UsuarioRepositorioSql : IUsuarioRepositorio
{
    private readonly string _cadenaConexion;
    private readonly ILogger<UsuarioRepositorioSql> _logger;
    private readonly ConditionalWeakTable<Usuario, EstadoOriginal> _originales = new();

    private sealed record EstadoOriginal(
        int? OrganizacionId, string Nombre, string Correo, string Hash,
        bool Activo, string Rol, string? Organizacion, DateTime? BloqueadoHastaUtc);

    public UsuarioRepositorioSql(IConfiguration configuracion, ILogger<UsuarioRepositorioSql> logger)
    {
        _logger = logger;
        _cadenaConexion = configuracion.GetConnectionString("EcoTransformDB")
            ?? throw new InvalidOperationException("Falta la conexión EcoTransformDB.");
    }

    public List<Usuario> ObtenerTodos()
    {
        using var conexion = Abrir();
        return Consultar(conexion, null, null, null);
    }

    public Usuario? BuscarPorId(int id)
    {
        using var conexion = Abrir();
        return Consultar(conexion, null, "u.UsuarioId = @valor",
            new SqlParameter("@valor", SqlDbType.Int) { Value = id }).SingleOrDefault();
    }

    public Usuario? BuscarPorCorreo(string correo)
    {
        ValidarLongitud(correo, 256, "correo");
        using var conexion = Abrir();
        return Consultar(conexion, null, "u.Correo = @valor",
            new SqlParameter("@valor", SqlDbType.NVarChar, 256) { Value = correo.Trim() })
            .SingleOrDefault();
    }

    public void Agregar(Usuario usuario)
    {
        ValidarUsuario(usuario);
        using var conexion = Abrir();
        using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        var organizacionId = ResolverOrganizacion(conexion, transaccion, usuario.Organizacion);
        var rolId = ResolverRol(conexion, transaccion, usuario.CodigoPerfil);

        using var comando = new SqlCommand(@"
            INSERT INTO seguridad.Usuarios (OrganizacionId, NombreCompleto, Correo, PasswordHash, Activo)
            OUTPUT INSERTED.UsuarioId
            VALUES (@organizacionId, @nombre, @correo, @hash, @activo);", conexion, transaccion);
        AgregarParametrosUsuario(comando, usuario, organizacionId);
        var id = (int)comando.ExecuteScalar()!;
        InsertarRol(conexion, transaccion, id, rolId);
        transaccion.Commit();
        usuario.Id = id;
        Recordar(usuario, organizacionId);
    }

    public void Guardar(Usuario usuario)
    {
        ValidarUsuario(usuario);
        if (!_originales.TryGetValue(usuario, out var original))
            throw new InvalidOperationException("El usuario debe consultarse antes de guardarse.");

        using var conexion = Abrir();
        using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        var actual = Consultar(conexion, transaccion, "u.UsuarioId = @valor",
            new SqlParameter("@valor", SqlDbType.Int) { Value = usuario.Id }).SingleOrDefault();
        if (actual is null || !_originales.TryGetValue(actual, out var estadoActual)
            || original != estadoActual)
            throw new InvalidOperationException(
                "El usuario cambió o dejó de existir. Vuelve a consultarlo antes de guardar.");

        var organizacionId = string.Equals(usuario.Organizacion, original.Organizacion,
            StringComparison.Ordinal)
            ? original.OrganizacionId
            : ResolverOrganizacion(conexion, transaccion, usuario.Organizacion);
        var cambioRol = !string.Equals(usuario.CodigoPerfil, original.Rol,
            StringComparison.OrdinalIgnoreCase);
        var rolId = cambioRol ? ResolverRol(conexion, transaccion, usuario.CodigoPerfil) : 0;

        using var comando = new SqlCommand(@"
            UPDATE seguridad.Usuarios
            SET OrganizacionId = @organizacionId, NombreCompleto = @nombre,
                Correo = @correo, PasswordHash = @hash, Activo = @activo,
                SecurityStamp = CASE WHEN @cambioClave = 1 THEN NEWID() ELSE SecurityStamp END
            WHERE UsuarioId = @id;", conexion, transaccion);
        AgregarParametrosUsuario(comando, usuario, organizacionId);
        comando.Parameters.Add("@cambioClave", SqlDbType.Bit).Value =
            !string.Equals(usuario.ClaveCifrada, original.Hash, StringComparison.Ordinal);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = usuario.Id;
        if (comando.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("No se pudo guardar el usuario.");

        if (cambioRol)
        {
            using var eliminar = new SqlCommand(
                "DELETE FROM seguridad.UsuarioRoles WHERE UsuarioId = @id;", conexion, transaccion);
            eliminar.Parameters.Add("@id", SqlDbType.Int).Value = usuario.Id;
            if (eliminar.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("El rol del usuario cambió durante la operación.");
            InsertarRol(conexion, transaccion, usuario.Id, rolId);
        }

        transaccion.Commit();
        Recordar(usuario, organizacionId);
    }

    public DateTime? RegistrarIntentoFallido(int id, int maximoIntentos, TimeSpan duracionBloqueo)
    {
        using var conexion = Abrir();
        // Un solo UPDATE atómico; al bloquear, el contador vuelve a 0 para dar nuevos intentos al expirar.
        using var comando = new SqlCommand(@"
            UPDATE seguridad.Usuarios
            SET IntentosFallidos = CASE WHEN IntentosFallidos + 1 >= @maximo THEN 0 ELSE IntentosFallidos + 1 END,
                BloqueadoHastaUtc = CASE WHEN IntentosFallidos + 1 >= @maximo THEN @hasta ELSE BloqueadoHastaUtc END
            WHERE UsuarioId = @id;
            SELECT BloqueadoHastaUtc FROM seguridad.Usuarios WHERE UsuarioId = @id;", conexion);
        comando.Parameters.Add("@maximo", SqlDbType.Int).Value = maximoIntentos;
        comando.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = DateTime.UtcNow.Add(duracionBloqueo);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
        return comando.ExecuteScalar() is DateTime hasta && hasta > DateTime.UtcNow ? hasta : null;
    }

    public void ReiniciarIntentos(int id)
    {
        using var conexion = Abrir();
        using var comando = new SqlCommand(@"
            UPDATE seguridad.Usuarios SET IntentosFallidos = 0, BloqueadoHastaUtc = NULL
            WHERE UsuarioId = @id AND (IntentosFallidos <> 0 OR BloqueadoHastaUtc IS NOT NULL);", conexion);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
        comando.ExecuteNonQuery();
    }

    private SqlConnection Abrir()
    {
        var conexion = new SqlConnection(_cadenaConexion);
        try { conexion.Open(); return conexion; }
        catch { conexion.Dispose(); throw; }
    }

    private List<Usuario> Consultar(SqlConnection conexion, SqlTransaction? transaccion,
        string? condicion, SqlParameter? parametro)
    {
        var sql = @"
            SELECT u.UsuarioId, u.OrganizacionId, u.NombreCompleto, u.Correo,
                   u.PasswordHash, u.Activo, u.BloqueadoHastaUtc, r.Codigo, o.Nombre
            FROM seguridad.Usuarios u
            LEFT JOIN seguridad.UsuarioRoles ur ON ur.UsuarioId = u.UsuarioId
            LEFT JOIN seguridad.Roles r ON r.RolId = ur.RolId
            LEFT JOIN seguridad.Organizaciones o ON o.OrganizacionId = u.OrganizacionId"
            + (condicion is null ? "" : " WHERE " + condicion)
            + " ORDER BY u.UsuarioId;";
        using var comando = new SqlCommand(sql, conexion, transaccion);
        if (parametro is not null) comando.Parameters.Add(parametro);
        using var lector = comando.ExecuteReader();
        var usuarios = new List<Usuario>();
        var ids = new HashSet<int>();
        while (lector.Read())
        {
            var id = lector.GetInt32(0);
            if (!ids.Add(id))
                throw new InvalidOperationException(
                    $"El usuario {id} tiene varios roles; el contrato actual admite solo uno.");
            if (lector.IsDBNull(7))
            {
                // Dato inconsistente: sin rol no puede representarse como Usuario; se omite para no romper el resto.
                _logger.LogWarning("El usuario {UsuarioId} no tiene un rol asignado y se omite.", id);
                continue;
            }

            var usuario = new Usuario
            {
                Id = id,
                NombreCompleto = lector.GetString(2),
                Correo = lector.GetString(3),
                ClaveCifrada = lector.GetString(4),
                Activo = lector.GetBoolean(5),
                BloqueadoHastaUtc = lector.IsDBNull(6) ? null : lector.GetDateTime(6),
                CodigoPerfil = lector.GetString(7),
                Organizacion = lector.IsDBNull(8) ? null : lector.GetString(8)
            };
            int? organizacionId = lector.IsDBNull(1) ? null : lector.GetInt32(1);
            Recordar(usuario, organizacionId);
            usuarios.Add(usuario);
        }
        return usuarios;
    }

    private void Recordar(Usuario usuario, int? organizacionId)
    {
        _originales.Remove(usuario);
        _originales.Add(usuario, new EstadoOriginal(organizacionId, usuario.NombreCompleto,
            usuario.Correo, usuario.ClaveCifrada, usuario.Activo, usuario.CodigoPerfil,
            usuario.Organizacion, usuario.BloqueadoHastaUtc));
    }

    private static int? ResolverOrganizacion(SqlConnection conexion, SqlTransaction transaccion,
        string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return null;
        ValidarLongitud(nombre.Trim(), 150, "organización");
        using var comando = new SqlCommand(
            "SELECT TOP (2) OrganizacionId FROM seguridad.Organizaciones WHERE Nombre = @nombre;",
            conexion, transaccion);
        comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 150).Value = nombre.Trim();
        using var lector = comando.ExecuteReader();
        if (!lector.Read())
            throw new InvalidOperationException("La organización indicada no existe.");
        var id = lector.GetInt32(0);
        if (lector.Read())
            throw new InvalidOperationException("Hay varias organizaciones con ese nombre; no se puede elegir una.");
        return id;
    }

    private static int ResolverRol(SqlConnection conexion, SqlTransaction transaccion, string codigo)
    {
        ValidarLongitud(codigo, 10, "perfil");
        using var comando = new SqlCommand(
            "SELECT RolId FROM seguridad.Roles WHERE Codigo = @codigo;", conexion, transaccion);
        comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 10).Value = codigo.Trim();
        return comando.ExecuteScalar() is int id
            ? id : throw new InvalidOperationException("El rol indicado no existe en SQL Server.");
    }

    private static void AgregarParametrosUsuario(SqlCommand comando, Usuario usuario, int? organizacionId)
    {
        comando.Parameters.Add("@organizacionId", SqlDbType.Int).Value = (object?)organizacionId ?? DBNull.Value;
        comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 120).Value = usuario.NombreCompleto;
        comando.Parameters.Add("@correo", SqlDbType.NVarChar, 256).Value = usuario.Correo;
        comando.Parameters.Add("@hash", SqlDbType.NVarChar, 500).Value = usuario.ClaveCifrada;
        comando.Parameters.Add("@activo", SqlDbType.Bit).Value = usuario.Activo;
    }

    private static void ValidarUsuario(Usuario usuario)
    {
        ValidarLongitud(usuario.NombreCompleto, 120, "nombre");
        ValidarLongitud(usuario.Correo, 256, "correo");
        ValidarLongitud(usuario.ClaveCifrada, 500, "hash");
        ValidarLongitud(usuario.CodigoPerfil, 10, "perfil");
        if (usuario.Organizacion is not null && usuario.Organizacion.Trim().Length > 150)
            throw new InvalidOperationException("La organización supera los 150 caracteres.");
    }

    private static void ValidarLongitud(string? valor, int maximo, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > maximo)
            throw new InvalidOperationException($"El campo {campo} está vacío o supera los {maximo} caracteres.");
    }

    private static void InsertarRol(SqlConnection conexion, SqlTransaction transaccion, int id, int rolId)
    {
        using var comando = new SqlCommand(
            "INSERT INTO seguridad.UsuarioRoles (UsuarioId, RolId) VALUES (@id, @rolId);",
            conexion, transaccion);
        comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
        comando.Parameters.Add("@rolId", SqlDbType.Int).Value = rolId;
        comando.ExecuteNonQuery();
    }
}

using System.Data;
using EcoTransform.Fase1.Api.Models;
using Microsoft.Data.SqlClient;

namespace EcoTransform.Fase1.Api.Data;

/// <summary>
/// Copia el catálogo de perfiles (fuente de verdad en código) a las tablas Permisos y RolesPermisos
/// para que la base de datos refleje los permisos de cada rol. Es idempotente.
/// </summary>
public static class SincronizadorPermisos
{
    public static void Sincronizar(string cadenaConexion, ILogger logger)
    {
        try
        {
            using var conexion = new SqlConnection(cadenaConexion);
            conexion.Open();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);

            foreach (var codigo in CatalogoPerfiles.Todos.SelectMany(p => p.Permisos).Distinct())
            {
                using var comando = new SqlCommand(@"
                    IF NOT EXISTS (SELECT 1 FROM seguridad.Permisos WITH (UPDLOCK, HOLDLOCK) WHERE Codigo = @codigo)
                        INSERT seguridad.Permisos (Codigo, Modulo, Descripcion, Activo)
                        VALUES (@codigo, @modulo, @descripcion, 1);", conexion, transaccion);
                var modulo = codigo.Split('.')[0];
                comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 200).Value = codigo;
                comando.Parameters.Add("@modulo", SqlDbType.NVarChar, 160).Value = modulo;
                comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 500).Value =
                    $"{codigo.Split('.')[1]} en {modulo}";
                comando.ExecuteNonQuery();
            }

            foreach (var perfil in CatalogoPerfiles.Todos)
            {
                using var borrar = new SqlCommand(@"
                    DELETE rp FROM seguridad.RolesPermisos rp
                    JOIN seguridad.Roles r ON r.RolId = rp.RolId
                    WHERE r.Codigo = @rol;", conexion, transaccion);
                borrar.Parameters.Add("@rol", SqlDbType.NVarChar, 10).Value = perfil.Codigo;
                borrar.ExecuteNonQuery();

                foreach (var permiso in perfil.Permisos.Distinct())
                {
                    using var insertar = new SqlCommand(@"
                        INSERT seguridad.RolesPermisos (RolId, PermisoId)
                        SELECT r.RolId, p.PermisoId
                        FROM seguridad.Roles r CROSS JOIN seguridad.Permisos p
                        WHERE r.Codigo = @rol AND p.Codigo = @permiso;", conexion, transaccion);
                    insertar.Parameters.Add("@rol", SqlDbType.NVarChar, 10).Value = perfil.Codigo;
                    insertar.Parameters.Add("@permiso", SqlDbType.NVarChar, 200).Value = permiso;
                    insertar.ExecuteNonQuery();
                }
            }

            transaccion.Commit();
        }
        catch (Exception ex)
        {
            // No impide arrancar: los permisos efectivos salen del catálogo en código, no de estas tablas.
            logger.LogWarning(ex, "No se pudieron sincronizar los permisos con la base de datos.");
        }
    }
}

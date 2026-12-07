namespace EcoTransform.Fase1.Api.Models;

public class Perfil
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public List<string> Permisos { get; set; } = new List<string>();
}

public static class CatalogoPerfiles
{
    public static readonly List<Perfil> Todos = new List<Perfil>
    {
        new Perfil
        {
            Codigo = "ADM",
            Nombre = "Administrador",
            Descripcion = "Administra usuarios, organizaciones y configuración general.",
            Permisos = new List<string>
            {
                "Usuarios.Leer", "Usuarios.Crear", "Usuarios.Editar", "Usuarios.Eliminar",
                "Organizaciones.Leer", "Organizaciones.Gestionar", "Permisos.Leer", "Permisos.Asignar",
                "Proveedores.Leer", "Proveedores.Gestionar", "Recepciones.Leer", "Recepciones.Gestionar",
                "Materiales.Leer", "Materiales.Gestionar", "ReglasClasificacion.Leer",
                "Lotes.Leer", "Lotes.Gestionar", "Inventario.Leer",
                "Productos.Leer", "Productos.Habilitar", "Productos.Publicar",
                "Recetas.Leer", "Recetas.Habilitar", "Recetas.Publicar",
                "CriteriosCalidad.Leer", "CriteriosCalidad.Habilitar",
                "Transformacion.Leer", "LaboratorioFabricacion.Leer", "Costos.Leer",
                "OrdenesSimuladas.Leer", "OrdenesSimuladas.Habilitar",
                "Optimizacion.Leer", "Escenarios.Leer", "Trazabilidad.Leer",
                "ImpactoAmbiental.Leer",
                "Reportes.Leer", "Reportes.Generar", "Reportes.Exportar"
            }
        },
        new Perfil
        {
            Codigo = "REC",
            Nombre = "Recepción",
            Descripcion = "Registra proveedores, recepciones, lotes e inventario.",
            Permisos = new List<string>
            {
                "Proveedores.Leer", "Proveedores.Gestionar",
                "Recepciones.Leer", "Recepciones.Gestionar",
                "Materiales.Leer", "ReglasClasificacion.Leer",
                "Lotes.Leer", "Lotes.Gestionar", "ClasificacionLotes.Ejecutar",
                "Inventario.Leer", "Inventario.Gestionar",
                "OrdenesSimuladas.Leer", "OrdenesSimuladas.Reservar",
                "Reportes.Leer"
            }
        },
        new Perfil
        {
            Codigo = "ING",
            Nombre = "Ingeniería",
            Descripcion = "Prepara productos, recetas y simulaciones de fabricación.",
            Permisos = new List<string>
            {
                "Materiales.Leer", "ReglasClasificacion.Leer", "ReglasClasificacion.Gestionar",
                "Lotes.Leer", "Inventario.Leer",
                "Productos.Leer", "Productos.Gestionar",
                "Recetas.Leer", "Recetas.Editar",
                "CriteriosCalidad.Leer", "CriteriosCalidad.Gestionar",
                "Transformacion.Leer", "Transformacion.Ejecutar",
                "LaboratorioFabricacion.Leer", "LaboratorioFabricacion.Ejecutar",
                "Costos.Leer", "Costos.Gestionar",
                "OrdenesSimuladas.Leer", "OrdenesSimuladas.Gestionar",
                "Optimizacion.Leer", "Optimizacion.Ejecutar",
                "Escenarios.Leer", "Escenarios.Comparar",
                "Trazabilidad.Leer", "ImpactoAmbiental.Leer", "Reportes.Leer"
            }
        },
        new Perfil
        {
            Codigo = "GES",
            Nombre = "Gestión ambiental y calidad",
            Descripcion = "Revisa reglas, calidad y resultados antes de publicarlos.",
            Permisos = new List<string>
            {
                "Materiales.Leer", "ReglasClasificacion.Leer", "ReglasClasificacion.Gestionar",
                "Lotes.Leer", "Inventario.Leer",
                "Productos.Leer", "Productos.Validar", "Productos.Publicar",
                "Recetas.Leer", "Recetas.Validar", "Recetas.Publicar",
                "CriteriosCalidad.Leer", "CriteriosCalidad.Validar",
                "Transformacion.Leer", "Transformacion.Validar",
                "LaboratorioFabricacion.Leer", "LaboratorioFabricacion.Validar",
                "Costos.Leer", "Costos.Validar",
                "OrdenesSimuladas.Leer", "OrdenesSimuladas.Validar",
                "Optimizacion.Leer", "Optimizacion.Validar",
                "Escenarios.Leer", "Escenarios.Validar",
                "Trazabilidad.Leer", "Trazabilidad.Gestionar",
                "ImpactoAmbiental.Leer", "ImpactoAmbiental.Gestionar",
                "Reportes.Leer", "Reportes.Generar"
            }
        },
        new Perfil
        {
            Codigo = "CLI",
            Nombre = "Cliente aliado",
            Descripcion = "Consulta fichas y resultados aprobados autorizados.",
            Permisos = new List<string>
            {
                "Proveedores.Leer", "Recepciones.Leer",
                "Productos.Leer", "Recetas.Leer", "CriteriosCalidad.Leer",
                "LaboratorioFabricacion.Leer", "OrdenesSimuladas.Leer",
                "Escenarios.Leer", "Trazabilidad.Leer", "ImpactoAmbiental.Leer",
                "Reportes.Leer",
                "Reportes.Exportar"
            }
        }
    };

    public static Perfil? Buscar(string codigo)
    {
        return Todos.FirstOrDefault(perfil =>
            perfil.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase));
    }
}

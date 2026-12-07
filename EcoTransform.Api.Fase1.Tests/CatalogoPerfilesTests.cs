using EcoTransform.Fase1.Api.Models;

namespace EcoTransform.Api.Fase1.Tests;

public class CatalogoPerfilesTests
{
    [Fact]
    public void Existen_los_cinco_perfiles_del_sistema() =>
        Assert.Equal(new[] { "ADM", "CLI", "GES", "ING", "REC" },
            CatalogoPerfiles.Todos.Select(p => p.Codigo).Order());

    [Fact]
    public void Todos_los_permisos_tienen_formato_Modulo_Accion_y_no_se_repiten_en_un_perfil()
    {
        foreach (var perfil in CatalogoPerfiles.Todos)
        {
            Assert.Equal(perfil.Permisos.Count, perfil.Permisos.Distinct().Count());
            Assert.All(perfil.Permisos, permiso =>
                Assert.Matches(@"^[A-Za-z]+\.[A-Za-z]+$", permiso));
        }
    }

    [Theory]
    [InlineData("rec", "ClasificacionLotes.Ejecutar", true)]
    [InlineData("ADM", "ClasificacionLotes.Ejecutar", false)]
    [InlineData("GES", "ClasificacionLotes.Ejecutar", false)]
    [InlineData("GES", "Lotes.Leer", true)]
    [InlineData("CLI", "Lotes.Leer", false)]
    [InlineData("CLI", "Proveedores.Gestionar", false)]
    [InlineData("ADM", "Proveedores.Gestionar", true)]
    [InlineData("ING", "Productos.Gestionar", true)]
    public void Cada_perfil_tiene_solo_los_permisos_esperados(string perfil, string permiso, bool esperado) =>
        Assert.Equal(esperado, CatalogoPerfiles.Buscar(perfil)!.Permisos.Contains(permiso));

    [Fact]
    public void Buscar_ignora_mayusculas_y_devuelve_nulo_si_no_existe()
    {
        Assert.NotNull(CatalogoPerfiles.Buscar("adm"));
        Assert.Null(CatalogoPerfiles.Buscar("XXX"));
    }
}

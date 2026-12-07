using EcoTransform.Fase1.Api.Contracts;

namespace EcoTransform.Api.Fase1.Tests;

public class ClaveSeguraTests
{
    [Theory]
    [InlineData("Segura#2026")]
    [InlineData("EcoDev!2026#")]
    [InlineData("Abcdef1!")]
    public void Acepta_claves_con_todos_los_requisitos(string clave) =>
        Assert.True(ClaveSeguraAttribute.Cumple(clave));

    [Theory]
    [InlineData("")]
    [InlineData("Ab1!")]            // muy corta
    [InlineData("abcdefg1!")]       // sin mayúscula
    [InlineData("ABCDEFG1!")]       // sin minúscula
    [InlineData("Abcdefgh!")]       // sin número
    [InlineData("Abcdefg12")]       // sin símbolo
    [InlineData("Abc defg 1")]      // el espacio no cuenta como símbolo
    public void Rechaza_claves_que_incumplen_algun_requisito(string clave) =>
        Assert.False(ClaveSeguraAttribute.Cumple(clave));

    [Fact]
    public void Rechaza_claves_de_mas_de_128_caracteres() =>
        Assert.False(ClaveSeguraAttribute.Cumple("Aa1!" + new string('x', 125)));

    [Fact]
    public void El_atributo_valida_valores_nulos_y_no_texto()
    {
        var atributo = new ClaveSeguraAttribute();
        Assert.False(atributo.IsValid(null));
        Assert.False(atributo.IsValid(123));
        Assert.True(atributo.IsValid("Segura#2026"));
    }
}

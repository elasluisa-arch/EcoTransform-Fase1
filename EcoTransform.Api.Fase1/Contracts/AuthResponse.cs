namespace EcoTransform.Fase1.Api.Contracts;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiraUtc { get; set; }
    public UsuarioResponse Usuario { get; set; } = new();
}

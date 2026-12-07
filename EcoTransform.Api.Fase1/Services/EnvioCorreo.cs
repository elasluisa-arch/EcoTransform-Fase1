using System.Net;
using System.Net.Mail;

namespace EcoTransform.Fase1.Api.Services;

public interface IEnvioCorreo
{
    void Enviar(string destino, string asunto, string cuerpo);
}

public class EnvioCorreo : IEnvioCorreo
{
    private readonly IConfiguration _configuracion;
    private readonly IHostEnvironment _entorno;
    private readonly ILogger<EnvioCorreo> _logger;

    public EnvioCorreo(
        IConfiguration configuracion,
        IHostEnvironment entorno,
        ILogger<EnvioCorreo> logger)
    {
        _configuracion = configuracion;
        _entorno = entorno;
        _logger = logger;
    }

    public void Enviar(string destino, string asunto, string cuerpo)
    {
        var servidor = _configuracion["Smtp:Servidor"];
        if (string.IsNullOrWhiteSpace(servidor))
        {
            // Sin SMTP el enlace solo se muestra en desarrollo; en otros entornos no debe quedar en los logs.
            if (_entorno.IsDevelopment())
                _logger.LogWarning("SMTP no configurado. Correo para {Destino} - {Asunto}:\n{Cuerpo}",
                    destino, asunto, cuerpo);
            else
                _logger.LogError("SMTP no configurado; no se envió el correo a {Destino}.", destino);
            return;
        }

        using var cliente = new SmtpClient(servidor, _configuracion.GetValue("Smtp:Puerto", 587))
        {
            EnableSsl = _configuracion.GetValue("Smtp:Ssl", true)
        };

        var usuario = _configuracion["Smtp:Usuario"];
        if (!string.IsNullOrWhiteSpace(usuario))
            cliente.Credentials = new NetworkCredential(usuario, _configuracion["Smtp:Clave"]);

        var remitente = _configuracion["Smtp:Remitente"] ?? "no-responder@ecotransform.local";
        using var mensaje = new MailMessage(remitente, destino, asunto, cuerpo);
        cliente.Send(mensaje);
    }
}

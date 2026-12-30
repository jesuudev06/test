namespace TorreNotificaciones.Core.Modelos;

public class MensajeCola
{
    public Guid Id { get; set; }
    public string Telefono { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public EstadoMensaje Estado { get; set; } = EstadoMensaje.Pendiente;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset? EnviadoEn { get; set; }
}

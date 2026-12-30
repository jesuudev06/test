namespace TorreNotificaciones.Mensajeria;

public sealed record MensajeEncoladoEvent(
    Guid Id,
    string Telefono,
    string Texto,
    DateTimeOffset CreadoEn);

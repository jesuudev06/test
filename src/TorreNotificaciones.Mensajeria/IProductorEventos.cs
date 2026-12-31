namespace TorreNotificaciones.Mensajeria;

public interface IProductorEventos
{
    Task PublicarAsync(MensajeEncoladoEvent evento, CancellationToken cancellationToken = default);
}

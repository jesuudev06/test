using TorreNotificaciones.Core.Modelos;

namespace TorreNotificaciones.Core.Mensajeria;

public interface IMetaWhatsAppClient
{
    Task EnviarAsync(MensajeCola mensaje, CancellationToken cancellationToken = default);
}

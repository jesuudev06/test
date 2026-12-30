using TorreNotificaciones.Core.Modelos;
using Xunit;

namespace TorreNotificaciones.Tests;

public class MensajeColaTests
{
    [Fact]
    public void MensajeNuevo_SeCreaEnEstadoPendiente()
    {
        var mensaje = new MensajeCola
        {
            Telefono = "+573001112233",
            Texto = "Mensaje de prueba"
        };

        Assert.Equal(EstadoMensaje.Pendiente, mensaje.Estado);
        Assert.Null(mensaje.EnviadoEn);
    }
}

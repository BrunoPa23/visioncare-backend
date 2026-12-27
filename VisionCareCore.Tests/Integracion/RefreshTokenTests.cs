using System.Net;

namespace VisionCareCore.Tests.Integracion;

public class RefreshTokenTests(VisionCareApiFactory factory) : IClassFixture<VisionCareApiFactory>
{
    [Fact]
    public async Task IniciarSesion_EnOtroDispositivo_NoCierraLaSesionDelPrimero()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var telefono = await usuario.IniciarSesionAsync();
        var tablet = await usuario.IniciarSesionAsync();

        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(telefono)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(tablet)).StatusCode);
    }

    [Fact]
    public async Task Refrescar_RotaElToken_ElNuevoSirveYElUsadoNo()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var original = await usuario.IniciarSesionAsync();

        var respuesta = await usuario.RefrescarAsync(original);
        var renovado = SesionDePrueba.LeerCookie(respuesta, "RefreshToken");

        Assert.NotEqual(original, renovado);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(renovado)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(original)).StatusCode);
    }
}

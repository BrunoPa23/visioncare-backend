using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Configuration;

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
    public async Task Refrescar_RotaElToken_ElNuevoSirve()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var original = await usuario.IniciarSesionAsync();

        var renovado = await RotarAsync(usuario, original);

        Assert.NotEqual(original, renovado);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(renovado)).StatusCode);
    }

    [Fact]
    public async Task Refrescar_ConUnTokenYaRotado_RevocaTodasLasSesionesDelUsuario()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var robado = await usuario.IniciarSesionAsync();
        var otroDispositivo = await usuario.IniciarSesionAsync();
        var renovado = await RotarAsync(usuario, robado);
        await AntedatarRotacionesAsync(usuario);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(robado)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(renovado)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(otroDispositivo)).StatusCode);
    }

    [Fact]
    public async Task Refrescar_ConUnTokenYaRotado_NoAfectaLaSesionIniciadaDespues()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var robado = await usuario.IniciarSesionAsync();
        await RotarAsync(usuario, robado);
        await AntedatarRotacionesAsync(usuario);
        await usuario.RefrescarAsync(robado);
        var sesionNueva = await usuario.IniciarSesionAsync();

        // Quien tiene la copia insiste: ya esta revocada y no puede cerrar la sesion nueva
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(robado)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(sesionNueva)).StatusCode);
    }

    [Fact]
    public async Task Refrescar_ReintentoInmediatoPorFalloDeRed_NoCierraLaSesion()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var original = await usuario.IniciarSesionAsync();
        await RotarAsync(usuario, original); // La app no llego a recibir esta respuesta

        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(original)).StatusCode);
    }

    [Fact]
    public async Task CerrarSesion_ConElJwtVencido_RevocaElRefreshToken()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var telefono = await usuario.IniciarSesionAsync();
        var tablet = await usuario.IniciarSesionAsync();

        // Solo viaja la cookie del refresh token, como cuando el JWT ya vencio
        Assert.Equal(HttpStatusCode.OK, (await usuario.CerrarSesionAsync(telefono)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(telefono)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(tablet)).StatusCode);
    }

    [Theory]
    [InlineData("desactivada")]
    [InlineData("eliminada")]
    public async Task CuentaNoVigente_NoPuedeIniciarNiRenovarLaSesion(string estado)
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var refreshToken = await usuario.IniciarSesionAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var cuenta = await context.AuthUsers.SingleAsync(u => u.Email == usuario.Email);
            if (estado == "eliminada") cuenta.Delete(); else cuenta.Deactivate();
            await context.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.SignInAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(refreshToken)).StatusCode);
    }

    private static async Task<string> RotarAsync(SesionDePrueba usuario, string refreshToken)
    {
        var respuesta = await usuario.RefrescarAsync(refreshToken);
        respuesta.EnsureSuccessStatusCode();
        return SesionDePrueba.LeerCookie(respuesta, "RefreshToken");
    }

    // Simula que las rotaciones ocurrieron hace una hora, fuera del margen de reintento
    private async Task AntedatarRotacionesAsync(SesionDePrueba usuario)
    {
        using var scope = factory.Services.CreateScope();
        var haceUnaHora = DateTime.UtcNow.AddHours(-1);
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().AuthUsersRefreshTokens
            .Where(rt => rt.AuthUser.Email == usuario.Email && rt.RotatedAt != null)
            .ExecuteUpdateAsync(cambios => cambios.SetProperty(rt => rt.RotatedAt, haceUnaHora));
    }
}

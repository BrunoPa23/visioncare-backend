using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Configuration;
using VisionCareCore.User.Domain.Model.Aggregates;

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

    [Fact]
    public async Task Refrescar_ConElTokenVencido_Responde401SinAfectarOtrasSesiones()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var vencido = await usuario.IniciarSesionAsync();
        await VencerTokensAsync(usuario);
        var vigente = await usuario.IniciarSesionAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(vencido)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await usuario.RefrescarAsync(vigente)).StatusCode);
    }

    [Fact]
    public async Task IniciarSesion_BorraLosTokensVencidosDelUsuario()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        await usuario.IniciarSesionAsync();
        await usuario.IniciarSesionAsync();
        await VencerTokensAsync(usuario);

        await usuario.IniciarSesionAsync();

        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, await TokensDe(scope, usuario).CountAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("token-inventado")]
    public async Task Refrescar_SinUnTokenConocido_Responde401(string refreshToken)
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.RefrescarAsync(refreshToken)).StatusCode);
    }

    [Fact]
    public async Task Refrescar_EntregaUnJwtNuevoQueSirveEnLosEndpointsProtegidos()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var respuesta = await usuario.RefrescarAsync(await usuario.IniciarSesionAsync());

        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", SesionDePrueba.LeerCookie(respuesta, "AuthToken"));

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/vc/v1/auth-user/me")).StatusCode);
    }

    [Fact]
    public async Task ElRefreshToken_SeGuardaSoloComoHash()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        var refreshToken = Uri.UnescapeDataString(await usuario.IniciarSesionAsync());

        using var scope = factory.Services.CreateScope();
        var guardado = await TokensDe(scope, usuario).SingleAsync();

        Assert.NotEqual(refreshToken, guardado.Token);
        Assert.Equal(64, guardado.Token.Length);
    }

    [Fact]
    public async Task ElUsuario_CargaSusRefreshTokensPorLaRelacion()
    {
        var usuario = await SesionDePrueba.RegistrarAsync(factory);
        await usuario.IniciarSesionAsync();
        await usuario.IniciarSesionAsync();

        using var scope = factory.Services.CreateScope();
        var cuenta = await scope.ServiceProvider.GetRequiredService<AppDbContext>().AuthUsers
            .Include(u => u.RefreshTokens)
            .SingleAsync(u => u.Email == usuario.Email);

        Assert.Equal(2, cuenta.RefreshTokens.Count);
    }

    private static IQueryable<AuthUserRefreshToken> TokensDe(IServiceScope scope, SesionDePrueba usuario) =>
        scope.ServiceProvider.GetRequiredService<AppDbContext>().AuthUsersRefreshTokens
            .Where(rt => rt.AuthUser.Email == usuario.Email);

    private async Task VencerTokensAsync(SesionDePrueba usuario)
    {
        using var scope = factory.Services.CreateScope();
        var ayer = DateTime.UtcNow.AddDays(-1);
        await TokensDe(scope, usuario).ExecuteUpdateAsync(cambios => cambios.SetProperty(rt => rt.ExpiryDate, ayer));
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
        await TokensDe(scope, usuario).Where(rt => rt.RotatedAt != null)
            .ExecuteUpdateAsync(cambios => cambios.SetProperty(rt => rt.RotatedAt, haceUnaHora));
    }
}

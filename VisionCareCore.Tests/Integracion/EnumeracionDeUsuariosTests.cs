using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using VisionCareCore.User.Application.Internal.OutboundServices;

namespace VisionCareCore.Tests.Integracion;

/// <summary>
/// Ni el registro ni el inicio de sesion deben revelar que correos tienen cuenta.
/// </summary>
public class EnumeracionDeUsuariosTests(VisionCareApiFactory factory) : IClassFixture<VisionCareApiFactory>
{
    private static object Registro(string email, string password) =>
        new { email, password, name = "Ana", lastName = "Prueba", birthday = "1960-05-01", visualImpairment = "Leve" };

    [Fact]
    public async Task Registro_ConUnCorreoYaUsado_RespondeIgualYNoCambiaLaCuenta()
    {
        var cliente = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.com";
        var primero = await cliente.PostAsJsonAsync("/vc/v1/authentication/sign-up", Registro(email, "Original1!"));

        var repetido = await cliente.PostAsJsonAsync("/vc/v1/authentication/sign-up", Registro(email, "Intruso1!"));

        Assert.Equal(HttpStatusCode.OK, primero.StatusCode);
        Assert.Equal(primero.StatusCode, repetido.StatusCode);
        Assert.Equal(await primero.Content.ReadAsStringAsync(), await repetido.Content.ReadAsStringAsync());

        async Task<HttpStatusCode> IniciarAsync(string password) =>
            (await cliente.PostAsJsonAsync("/vc/v1/authentication/sign-in", new { email, password })).StatusCode;
        Assert.Equal(HttpStatusCode.OK, await IniciarAsync("Original1!"));
        Assert.Equal(HttpStatusCode.Unauthorized, await IniciarAsync("Intruso1!"));
    }

    [Fact]
    public async Task InicioDeSesion_ConUnCorreoSinCuenta_VerificaUnHashIgual()
    {
        var hashing = Substitute.For<IHashingService>();
        using var api = new VisionCareApiFactory().WithWebHostBuilder(b =>
            b.ConfigureTestServices(services => services.AddScoped(_ => hashing)));

        var respuesta = await api.CreateClient().PostAsJsonAsync("/vc/v1/authentication/sign-in",
            new { email = "no-existe@test.com", password = "Clave123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        hashing.Received(1).VerifyPassword("Clave123!", null);
    }
}

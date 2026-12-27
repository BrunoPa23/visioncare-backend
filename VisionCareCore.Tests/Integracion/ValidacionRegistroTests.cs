using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VisionCareCore.Tests.Integracion;

public class ValidacionRegistroTests(VisionCareApiFactory factory) : IClassFixture<VisionCareApiFactory>
{
    // El mismo cuerpo que envia la app
    private static Dictionary<string, object?> RegistroValido() => new()
    {
        ["email"] = $"{Guid.NewGuid():N}@test.com",
        ["password"] = "Clave123!",
        ["name"] = "Ana",
        ["lastName"] = "Prueba",
        ["birthday"] = "1960-05-01T00:00:00.000",
        ["visualImpairment"] = "Leve"
    };

    private Task<HttpResponseMessage> RegistrarAsync(Dictionary<string, object?> cuerpo) =>
        factory.CreateClient().PostAsJsonAsync("/vc/v1/authentication/sign-up", cuerpo);

    [Theory]
    [InlineData("email", null)]
    [InlineData("email", "sin-arroba.com")]
    [InlineData("email", "ana@sin-punto")]
    [InlineData("password", "Corta1!")]
    [InlineData("name", "   ")]
    [InlineData("lastName", null)]
    [InlineData("birthday", null)]
    [InlineData("birthday", "1850-01-01")]
    [InlineData("birthday", "2999-01-01")]
    [InlineData("visualImpairment", null)]
    public async Task Registro_ConUnCampoInvalido_Responde400ConElMotivo(string campo, string? valor)
    {
        var cuerpo = RegistroValido();
        cuerpo[campo] = valor;

        var respuesta = await RegistrarAsync(cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Los datos enviados no son válidos.", problema.GetProperty("title").GetString());
        var errores = problema.GetProperty("errors").EnumerateObject().Single();
        Assert.Equal(campo, errores.Name, ignoreCase: true);
        Assert.Equal(errores.Value[0].GetString(), problema.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("password", 101)]
    [InlineData("name", 101)]
    [InlineData("lastName", 101)]
    public async Task Registro_ConUnCampoDemasiadoLargo_Responde400(string campo, int largo)
    {
        var cuerpo = RegistroValido();
        cuerpo[campo] = new string('a', largo);

        Assert.Equal(HttpStatusCode.BadRequest, (await RegistrarAsync(cuerpo)).StatusCode);
    }

    [Theory]
    [InlineData("Extrema")]
    [InlineData("99")]
    public async Task Registro_ConUnNivelVisualDesconocido_Responde400(string nivel)
    {
        var cuerpo = RegistroValido();
        cuerpo["visualImpairment"] = nivel;

        Assert.Equal(HttpStatusCode.BadRequest, (await RegistrarAsync(cuerpo)).StatusCode);
    }

    [Fact]
    public async Task Registro_ConUnaFechaIlegible_NoMuestraElErrorTecnico()
    {
        var cuerpo = RegistroValido();
        cuerpo["birthday"] = "ayer";

        var respuesta = await RegistrarAsync(cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("El formato de los datos enviados no es el esperado.", problema.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Registro_ConLosLimitesPermitidos_CreaLaCuentaYDejaIniciarSesion()
    {
        var cuerpo = RegistroValido();
        cuerpo["password"] = new string('ñ', 100);
        cuerpo["name"] = new string('a', 100);

        Assert.Equal(HttpStatusCode.OK, (await RegistrarAsync(cuerpo)).StatusCode);

        var login = await factory.CreateClient().PostAsJsonAsync("/vc/v1/authentication/sign-in",
            new { email = cuerpo["email"], password = cuerpo["password"] });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }
}

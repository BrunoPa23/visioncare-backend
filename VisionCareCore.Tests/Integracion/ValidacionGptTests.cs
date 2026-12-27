using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using VisionCareCore.OpenAI.Infrastructure.ExternalAPIs.OpenAI;
using VisionCareCore.OpenAI.Interfaces.REST.Resources;

namespace VisionCareCore.Tests.Integracion;

/// <summary>
/// El cliente de OpenAI se reemplaza por uno falso para comprobar que lo invalido nunca lo llama.
/// </summary>
public sealed class ValidacionGptTests : IDisposable
{
    private readonly IGptClient _gpt = Substitute.For<IGptClient>();
    private readonly WebApplicationFactory<Program> _api;

    public ValidacionGptTests()
    {
        _gpt.SendRequestAsync(Arg.Any<GptRequest>()).Returns(new GptResponse { Medicamento = "Paracetamol", Tipo = "que_es", Contenido = "Analgesico" });
        _api = new VisionCareApiFactory().WithWebHostBuilder(b =>
            b.ConfigureTestServices(services => services.AddScoped(_ => _gpt)));
    }

    [Theory]
    [InlineData("que_es")]
    [InlineData("efectos_secundarios")]
    [InlineData("instrucciones")]
    [InlineData("advertencias")]
    public async Task Consulta_ConLosTiposQueUsaLaApp_LlegaAlAsistente(string tipo)
    {
        var (cliente, _) = await ClienteAutenticado.CrearAsync(_api);

        var respuesta = await cliente.PostAsJsonAsync("/vc/v1/gpt/test", new { tipo, texto = new string('a', 2000) });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        await _gpt.Received(1).SendRequestAsync(Arg.Is<GptRequest>(r => r.Tipo == tipo));
    }

    [Theory]
    [InlineData("escribe_un_poema", 10, "Tipo")]
    [InlineData(null, 10, "Tipo")]
    [InlineData("que_es", 0, "Texto")]
    [InlineData("que_es", 2001, "Texto")]
    public async Task Consulta_Invalida_Responde400SinLlamarAlAsistente(string? tipo, int largo, string campo)
    {
        var (cliente, _) = await ClienteAutenticado.CrearAsync(_api);

        var respuesta = await cliente.PostAsJsonAsync("/vc/v1/gpt/test", new { tipo, texto = new string('a', largo) });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(campo, problema.GetProperty("errors").EnumerateObject().Single().Name);
        await _gpt.DidNotReceiveWithAnyArgs().SendRequestAsync(default!);
    }

    public void Dispose() => _api.Dispose();
}

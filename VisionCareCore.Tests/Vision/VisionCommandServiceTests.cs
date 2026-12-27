using Microsoft.AspNetCore.Http;
using NSubstitute;
using VisionCareCore.OpenAI.Infrastructure.ExternalAPIs.OpenAI;
using VisionCareCore.OpenAI.Interfaces.REST.Resources;
using VisionCareCore.Vision.Application.Internal.CommandServices;
using VisionCareCore.Vision.Infrastructure.ExternalAPIs.Azure;

namespace VisionCareCore.Tests.Vision;

public class VisionCommandServiceTests
{
    [Theory]
    [InlineData(50, 50)]
    [InlineData(5000, 2000)]
    public async Task Analizar_EnviaElTextoReconocidoRecortadoAlLimite(int reconocido, int enviado)
    {
        var imagen = Substitute.For<IFormFile>();
        var vision = Substitute.For<IVisionClient>();
        var gpt = Substitute.For<IGptClient>();
        vision.RecognizeImageAsync(imagen).Returns(new string('a', reconocido));

        await new VisionCommandService(vision, gpt).AnalyzeImageAsync(imagen);

        await gpt.Received(1).SendRequestAsync(Arg.Is<GptRequest>(r => r.Tipo == "que_es" && r.Texto.Length == enviado));
    }
}

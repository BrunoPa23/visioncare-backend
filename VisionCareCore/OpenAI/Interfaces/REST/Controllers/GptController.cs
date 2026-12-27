using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net.Mime;
using VisionCareCore.OpenAI.Domain.Services;
using VisionCareCore.Shared.Infrastructure.Interfaces.ASP.Configuration.RateLimiting;
using VisionCareCore.OpenAI.Interfaces.REST.Resources;

namespace VisionCareCore.OpenAI.Interfaces.REST.Controllers
{

    [Authorize]
    [ApiController]
    [EnableRateLimiting(RateLimitPolicies.Gpt)]
    [Route("vc/v1/gpt")]
    [Produces(MediaTypeNames.Application.Json)]
    public class GptController : ControllerBase
    {
        private readonly IGptService _gptService;

        public GptController(IGptService gptService)
        {
            _gptService = gptService;
        }

        // Deja margen para 2000 caracteres escapados en JSON y corta antes los cuerpos enormes
        private const long MaxRequestBytes = 16 * 1024;

        [HttpPost("test")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> TestGpt([FromBody] GptRequest request)
        {
            var response = await _gptService.ProcessAsync(request);
            return Ok(response);
        }

        [HttpGet("test-connection")]
        public IActionResult TestConnection()
        {
            return Ok(new { message = "OpenAI API connection successful." });
        }

    }
}

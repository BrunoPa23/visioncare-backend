using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VisionCareCore.User.Domain.Model.Queries;
using VisionCareCore.User.Domain.Services;
using VisionCareCore.Shared.Infrastructure.Interfaces.ASP.Extensions;
using VisionCareCore.User.Interfaces.REST.Transform;

namespace VisionCareCore.User.Interfaces.REST.Controllers;

[Authorize]
[ApiController]
[Route("vc/v1/[controller]")]
[Produces(MediaTypeNames.Application.Json)]
public class AuthUserController(
    IAuthUserQueryService authUserQueryService) : ControllerBase
{
    /**
     * <summary>
     *     Get user by id endpoint. It allows to get a user by id
     * </summary>
     * <param name="authUserId">The user id</param>
     * <returns>The user resource</returns>
     */
    [HttpGet("{authUserId}")]
    public async Task<IActionResult> GetAuthUserById(Guid authUserId)
    {
        var currentUserId = User.GetUserId();
        if (currentUserId is null) return Unauthorized();

        // Un usuario solo puede consultar sus propios datos
        if (authUserId != currentUserId) return Forbid();

        var getAuthUserByIdQuery = new GetAuthUserByIdQuery(authUserId);
        var user = await authUserQueryService.Handle(getAuthUserByIdQuery);
        if (user is null) return NotFound();
        var userResource = AuthUserResourceFromEntityAssembler.ToResourceFromEntity(user);
        return Ok(userResource);
    }

    
    [HttpGet("me")]
    public async Task<IActionResult> GetAuthenticatedUser()
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized(new { message = "No se encontró el ID del usuario" });

        // El JWT puede seguir vigente aunque la cuenta ya no exista
        var user = await authUserQueryService.Handle(new GetAuthUserByIdQuery(userId.Value));
        if (user is null) return NotFound(new { message = "Usuario no encontrado" });

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            name = user.Name,
            visualImpairment = user.VisualImpairment.ToString()
        });
    }



    
    
}
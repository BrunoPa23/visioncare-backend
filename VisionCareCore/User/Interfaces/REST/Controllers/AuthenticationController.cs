using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using VisionCareCore.Shared.Infrastructure.Interfaces.ASP.Configuration.RateLimiting;
using VisionCareCore.User.Application.Internal.OutboundServices;
using VisionCareCore.User.Domain.Model.Aggregates;
using VisionCareCore.User.Domain.Model.Commands;
using VisionCareCore.User.Domain.Repositories;
using VisionCareCore.User.Domain.Services;
using VisionCareCore.User.Infrastructure.Tokens.JWT.Configurations;
using VisionCareCore.User.Interfaces.REST.Resources;
using VisionCareCore.User.Interfaces.REST.Transform;

namespace VisionCareCore.User.Interfaces.REST.Controllers;

[Authorize]
[ApiController]
[Route("vc/v1/authentication")]
[Produces(MediaTypeNames.Application.Json)]
public class AuthenticationController(
    IAuthUserCommandService userCommandService,
    IAuthUserRepository authUserRepository,
    ITokenService tokenService,
    IOptions<TokenSettings> tokenSettings) : ControllerBase
{
    [HttpPost("sign-in")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.SignIn)]
    public async Task<IActionResult> SignIn([FromBody] SignInResource signInResource)
    {
        var user = await authUserRepository.FindByEmailAsync(signInResource.Email);
        // La misma respuesta para todos los casos: no revela si la cuenta existe o esta desactivada
        if (user == null || !BCrypt.Net.BCrypt.Verify(signInResource.Password, user.PasswordHash) || !user.CanSignIn)
        {
            return Unauthorized(new { message = "Usuario o contraseña incorrectos" });
        }

        var jwtToken = tokenService.GenerateToken(user);
        var refreshToken = tokenService.GenerateRefreshToken();

        await tokenService.StoreRefreshToken(user.Id, refreshToken);

        EscribirCookies(jwtToken, refreshToken);

        return Ok(new { message = "Inicio de sesión exitoso" });
    }

    [HttpPost("sign-up")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.SignUp)]
    public async Task<IActionResult> SignUp([FromBody] SignUpResource signUpResource)
    {
        var existingUser = await authUserRepository.FindByEmailAsync(signUpResource.Email);
        if (existingUser != null)
        {
            return BadRequest(new { message = "El usuario ya existe" });
        }

        var signUpCommand = SignUpCommandFromResourceAssembler.ToCommand(signUpResource);
        if (signUpCommand is null)
        {
            return BadRequest(new { message = "Nivel de discapacidad visual inválido" });
        }

        await userCommandService.Handle(signUpCommand);

        return Ok(new { message = "Usuario creado exitosamente" });
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.RefreshToken)]
    public async Task<IActionResult> RefreshToken()
    {
        var refreshToken = Request.Cookies["RefreshToken"];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new { message = "No hay refresh token disponible" });
        }

        var userId = await tokenService.ValidateRefreshToken(refreshToken);
        if (userId == null)
        {
            return Unauthorized(new { message = "Refresh token inválido o expirado" });
        }

        var user = await authUserRepository.FindByIdAsync(userId.Value);
        if (user is null || !user.CanSignIn)
        {
            return Unauthorized(new { message = "Refresh token inválido o expirado" });
        }

        var newJwtToken = tokenService.GenerateToken(user);
        var newRefreshToken = tokenService.GenerateRefreshToken();

        await tokenService.RotateRefreshToken(refreshToken, newRefreshToken);

        EscribirCookies(newJwtToken, newRefreshToken);

        return Ok(new { message = "Token renovado exitosamente" });
    }

    // Sin exigir un JWT vigente: basta la cookie del refresh token para poder revocarlo
    [HttpPost("sign-out")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies["RefreshToken"];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            await tokenService.RevokeRefreshToken(refreshToken);
        }

        Response.Cookies.Delete("AuthToken");
        Response.Cookies.Delete("RefreshToken");

        return Ok(new { message = "Logout exitoso" });
    }

    private void EscribirCookies(string jwtToken, string refreshToken)
    {
        var ahora = DateTimeOffset.UtcNow;
        Response.Cookies.Append("AuthToken", jwtToken, OpcionesDeCookie(ahora.AddMinutes(tokenSettings.Value.AccessTokenMinutes)));
        Response.Cookies.Append("RefreshToken", refreshToken, OpcionesDeCookie(ahora.AddDays(tokenSettings.Value.RefreshTokenDays)));
    }

    private static CookieOptions OpcionesDeCookie(DateTimeOffset vence) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        Expires = vence
    };
}

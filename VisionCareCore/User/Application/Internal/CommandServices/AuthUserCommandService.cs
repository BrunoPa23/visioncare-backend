
using Microsoft.EntityFrameworkCore;
using VisionCareCore.Shared.Domain.Repositories;
using VisionCareCore.User.Application.Internal.OutboundServices;
using VisionCareCore.User.Domain.Model.Aggregates;
using VisionCareCore.User.Domain.Model.Commands;
using VisionCareCore.User.Domain.Repositories;
using VisionCareCore.User.Domain.Services;

namespace VisionCareCore.User.Application.Internal.CommandServices;

public class AuthUserCommandService(
    IAuthUserRepository userRepository,
    ITokenService tokenService,
    IHashingService hashingService,
    IUnitOfWork unitOfWork,
    ILogger<AuthUserCommandService> logger)
    : IAuthUserCommandService
{
    /**
     * <summary>
     *     Handle sign in command
     * </summary>
     * <param name="command">The sign in command</param>
     * <returns>The authenticated user and the JWT token</returns>
     */
    public async Task<(AuthUser authUser, string token)> Handle(SignInCommand command)
    {
        var user = await userRepository.FindByEmailAsync(command.Email);

        if (!hashingService.VerifyPassword(command.Password, user?.PasswordHash) || user is not { CanSignIn: true })
            throw new Exception("Invalid username or password");

        var token = tokenService.GenerateToken(user);

        return (user, token);
    }

   

    /**
     * <summary>
     *     Handle sign up command
     * </summary>
     * <param name="command">The sign up command</param>
     * <returns>Nothing: if the email is already registered no user is created and nobody is told.</returns>
     */
    public async Task Handle(SignUpCommand command)
    {
        // El hash va primero para tardar lo mismo exista o no el correo
        var hashedPassword = hashingService.HashPassword(command.Password);

        if (userRepository.ExistsByEmail(command.Email))
        {
            logger.LogInformation("Registro con un correo que ya tiene cuenta; no se crea otra");
            return;
        }

        var user = new AuthUser(
            command.Email,
            hashedPassword,
            command.Name,
            command.LastName,
            command.Birthday,
            command.DateCreatedAt,
            command.VisualImpairment);

        try
        {
            await userRepository.AddAsync(user);
            await unitOfWork.CompleteAsync();
        }
        catch (DbUpdateException) when (userRepository.ExistsByEmail(command.Email))
        {
            // Dos registros simultaneos con el mismo correo: el indice unico deja pasar solo uno
            logger.LogInformation("Registro simultaneo con el mismo correo; no se crea otra cuenta");
        }
    }
}
using Microsoft.EntityFrameworkCore;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Configuration;
using VisionCareCore.Shared.Infrastructure.Persistence.EFC.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;
using VisionCareCore.User.Domain.Repositories;

namespace VisionCareCore.User.Infrastructure.Persistence.EFC.Repositories;

/// <summary>
/// Repositorio de refresh tokens; AddAsync y UpdateAsync (que guardan al instante) vienen de BaseRepository.
/// </summary>
public class AuthUserRefreshTokenRepository(AppDbContext context)
    : BaseRepository<AuthUserRefreshToken>(context), IAuthUserRefreshTokenRepository
{
    public async Task<AuthUserRefreshToken?> GetByTokenAsync(string token) =>
        await Context.AuthUsersRefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token);

    public async Task RevokeAsync(AuthUserRefreshToken refreshToken)
    {
        refreshToken.IsRevoked = true;
        await UpdateAsync(refreshToken);
    }

    public async Task ReplaceAsync(AuthUserRefreshToken usado, AuthUserRefreshToken nuevo)
    {
        // Se conserva la primera fecha para que el margen de reintento no se extienda
        usado.RotatedAt ??= DateTime.UtcNow;
        Context.AuthUsersRefreshTokens.Add(nuevo);
        await Context.SaveChangesAsync();
    }

    public async Task RevokeAllAsync(Guid userId) =>
        await Context.AuthUsersRefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ExecuteUpdateAsync(cambios => cambios.SetProperty(rt => rt.IsRevoked, true));

    public async Task DeleteExpiredAsync(Guid userId) =>
        await Context.AuthUsersRefreshTokens
            .Where(rt => rt.UserId == userId && rt.ExpiryDate < DateTime.UtcNow)
            .ExecuteDeleteAsync();
}

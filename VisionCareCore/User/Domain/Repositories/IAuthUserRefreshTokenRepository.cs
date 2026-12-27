using VisionCareCore.Shared.Domain.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;

namespace VisionCareCore.User.Domain.Repositories;

public interface IAuthUserRefreshTokenRepository : IBaseRepository<AuthUserRefreshToken>
{
    Task<AuthUserRefreshToken?> GetByTokenAsync(string token);
    Task RevokeAsync(AuthUserRefreshToken refreshToken);

    // Revoca el token usado y guarda su reemplazo en una sola operacion
    Task ReplaceAsync(AuthUserRefreshToken usado, AuthUserRefreshToken nuevo);

    Task DeleteExpiredAsync(Guid userId);
}

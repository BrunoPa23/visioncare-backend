using VisionCareCore.Shared.Domain.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;

namespace VisionCareCore.User.Domain.Repositories;

public interface IAuthUserRefreshTokenRepository : IBaseRepository<AuthUserRefreshToken>
{
    Task<AuthUserRefreshToken?> GetByTokenAsync(string token);
    Task RevokeAsync(AuthUserRefreshToken refreshToken);

    // Marca el token usado como rotado y guarda su reemplazo en una sola operacion
    Task ReplaceAsync(AuthUserRefreshToken usado, AuthUserRefreshToken nuevo);

    Task RevokeAllAsync(Guid userId);

    Task DeleteExpiredAsync(Guid userId);
}

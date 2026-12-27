using VisionCareCore.Shared.Domain.Repositories;
using VisionCareCore.User.Domain.Model.Aggregates;

namespace VisionCareCore.User.Domain.Repositories;

public interface IAuthUserRefreshTokenRepository : IBaseRepository<AuthUserRefreshToken>
{
    Task<AuthUserRefreshToken?> GetByTokenAsync(string token);

    // Estas dos operaciones van directo a la base, sin esperar a CompleteAsync
    Task RevokeAllAsync(Guid userId);

    Task DeleteExpiredAsync(Guid userId);
}

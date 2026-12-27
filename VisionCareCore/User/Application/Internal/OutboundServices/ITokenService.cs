namespace VisionCareCore.User.Application.Internal.OutboundServices;

public interface ITokenService
{
    /// <summary>
    /// Generate a JWT access token. It does not create or store a refresh token;
    /// callers use GenerateRefreshToken and StoreRefreshToken for that.
    /// </summary>
    /// <param name="user">The user to generate the token for</param>
    /// <returns>The generated access token</returns>
    string GenerateToken(Domain.Model.Aggregates.AuthUser user);

    /// <summary>
    /// Validate a JWT token
    /// </summary>
    /// <param name="token">The token to validate</param>
    /// <returns>The user id if the token is valid, null otherwise</returns>
    (Guid? UserId, string Role) ValidateToken(string token); // 🔥 Devuelve también el rol

    /// <summary>
    /// Generate a Refresh Token
    /// </summary>
    /// <returns>A new Refresh Token</returns>
    string GenerateRefreshToken();

    /// <summary>
    /// Store a Refresh Token for a user. The user keeps the tokens of other devices.
    /// </summary>
    /// <param name="userId">The user ID</param>
    /// <param name="refreshToken">The refresh token</param>
    /// <returns>A task representing the async operation</returns>
    Task StoreRefreshToken(Guid userId, string refreshToken);

    /// <summary>
    /// Mark the Refresh Token that was just used as rotated and store its replacement
    /// </summary>
    /// <param name="usedRefreshToken">The valid refresh token sent by the client</param>
    /// <param name="newRefreshToken">The refresh token that replaces it</param>
    /// <returns>A task representing the async operation</returns>
    Task RotateRefreshToken(string usedRefreshToken, string newRefreshToken);

    /// <summary>
    /// Validate a Refresh Token. If it was already rotated, all the user's tokens are revoked.
    /// </summary>
    /// <param name="refreshToken">The refresh token sent by the client</param>
    /// <returns>The owner's user ID if the token is valid, null otherwise</returns>
    Task<Guid?> ValidateRefreshToken(string refreshToken);

    /// <summary>
    /// Remove a Refresh Token
    /// </summary>
    /// <param name="userId">The user ID</param>
    /// <returns>A task representing the async operation</returns>
    Task RevokeRefreshToken(string refreshToken);
}
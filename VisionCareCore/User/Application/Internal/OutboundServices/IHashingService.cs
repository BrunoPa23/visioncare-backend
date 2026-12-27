namespace VisionCareCore.User.Application.Internal.OutboundServices;

public interface IHashingService
{
    /**
     * <summary>
     *     Hash a password
     * </summary>
     * <param name="password">The password to hash</param>
     * <returns>The hashed password</returns>
     */
    string HashPassword(string password);

    /**
     * <summary>
     *     Verify a password. Without a hash (the user does not exist) it takes the same
     *     time and returns false, so the response time does not reveal registered emails.
     * </summary>
     * <param name="password">The password to verify</param>
     * <param name="passwordHash">The password hash to verify against, or null if there is no user</param>
     * <returns>True if the password is valid, false otherwise</returns>
     */
    bool VerifyPassword(string password, string? passwordHash);
}
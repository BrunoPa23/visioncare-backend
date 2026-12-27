using VisionCareCore.User.Application.Internal.OutboundServices;
using BCryptNet = BCrypt.Net.BCrypt;

namespace VisionCareCore.User.Infrastructure.Hashing.BCrypt.Services;

public class HashingService : IHashingService
{
    // Se genera con el mismo costo que los hashes reales para que verificarlo tarde lo mismo
    private static readonly string DummyHash = BCryptNet.HashPassword(Guid.NewGuid().ToString());

    /**
     * <summary>
     *     This method hashes a password.
     * </summary>
     * <param name="password">The password to passwordHash.</param>
     * <returns>The hashed password.</returns>
     */
    public string HashPassword(string password)
    {
        return BCryptNet.HashPassword(password);
    }

    /**
     * <summary>
     *     This method validates a password against a passwordHash.
     * </summary>
     * <param name="password">The password to validate.</param>
     * <param name="passwordHash">The passwordHash to validate against.</param>
     * <returns>True if the password is valid, false otherwise.</returns>
     */
    public bool VerifyPassword(string password, string? passwordHash)
    {
        var matches = BCryptNet.Verify(password, passwordHash ?? DummyHash);
        return matches && passwordHash is not null;
    }
}
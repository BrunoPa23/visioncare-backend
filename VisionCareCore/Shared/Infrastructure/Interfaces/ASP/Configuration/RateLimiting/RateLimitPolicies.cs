namespace VisionCareCore.Shared.Infrastructure.Interfaces.ASP.Configuration.RateLimiting;

/// <summary>
/// Nombres de las politicas de rate limiting usadas en [EnableRateLimiting].
/// </summary>
public static class RateLimitPolicies
{
    public const string Vision = "vision";
    public const string Gpt = "gpt";
    public const string SignIn = "sign-in";
    public const string SignUp = "sign-up";
    public const string RefreshToken = "refresh-token";
}

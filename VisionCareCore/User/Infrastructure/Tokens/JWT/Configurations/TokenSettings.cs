using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace VisionCareCore.User.Infrastructure.Tokens.JWT.Configurations;

/// <summary>
/// Firma y duracion de los tokens (seccion TokenSettings). El secreto va en user-secrets o variables de entorno.
/// </summary>
public class TokenSettings
{
    public const string Seccion = "TokenSettings";

    // HMAC-SHA256 necesita una clave de 256 bits
    public const int MinSecretBytes = 32;

    [Required]
    public string Secret { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; set; } = 30;

    [Range(1, 365)]
    public int RefreshTokenDays { get; set; } = 30;

    // Tiempo en que un refresh token ya rotado se acepta otra vez, por si la app no recibio el nuevo
    [Range(0, 300)]
    public int RefreshTokenGraceSeconds { get; set; } = 30;

    public bool HasValidSecret() => Encoding.UTF8.GetByteCount(Secret) >= MinSecretBytes;

    public SymmetricSecurityKey GetSigningKey() => new(Encoding.UTF8.GetBytes(Secret));
}

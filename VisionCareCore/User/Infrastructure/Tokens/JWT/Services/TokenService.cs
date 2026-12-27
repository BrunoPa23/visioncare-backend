using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VisionCareCore.Shared.Domain.Repositories;
using VisionCareCore.User.Application.Internal.OutboundServices;
using VisionCareCore.User.Domain.Model.Aggregates;
using VisionCareCore.User.Domain.Repositories;
using VisionCareCore.User.Infrastructure.Tokens.JWT.Configurations;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;

namespace VisionCareCore.User.Infrastructure.Tokens.JWT.Services
{
    public class TokenService : ITokenService
    {
        private readonly TokenSettings _tokenSettings;
        private readonly IAuthUserRefreshTokenRepository _refreshTokenRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<TokenService> _logger;

        public TokenService(
            IOptions<TokenSettings> tokenSettings,
            IAuthUserRefreshTokenRepository refreshTokenRepository,
            IUnitOfWork unitOfWork,
            ILogger<TokenService> logger
            ) 
        {
            _tokenSettings = tokenSettings?.Value ?? throw new ArgumentNullException(nameof(tokenSettings));
            _refreshTokenRepository = refreshTokenRepository ?? throw new ArgumentNullException(nameof(refreshTokenRepository));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger;
        }

        /// <summary>
        /// Generate a new JWT token
        /// </summary>
        public string GenerateToken(AuthUser user)
        {
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()), // ✅ Reemplaza ClaimTypes.Sid por sub
                    new Claim(ClaimTypes.Name, user.Email),
                    new Claim("visualImpairment", user.VisualImpairment.ToString())
                }),
                Issuer = _tokenSettings.Issuer,
                Audience = _tokenSettings.Audience,
                Expires = DateTime.UtcNow.AddMinutes(_tokenSettings.AccessTokenMinutes),
                SigningCredentials = new SigningCredentials(_tokenSettings.GetSigningKey(), SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }


        
        /// <summary>
        /// Validate the JWT token
        /// </summary>
        public (Guid? UserId, string Role) ValidateToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                return (null, null);

            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = _tokenSettings.GetSigningKey(),
                    ValidateIssuer = true,
                    ValidIssuer = _tokenSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = _tokenSettings.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
                var jwtToken = (JwtSecurityToken)validatedToken;

                var userId = jwtToken.Claims.First(claim => claim.Type == JwtRegisteredClaimNames.Sub).Value;
                var role = jwtToken.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Role)?.Value;

                return (Guid.Parse(userId), role);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Token JWT invalido");
                return (null, null);
            }
        }




        /// <summary>
        /// Generate a secure Refresh Token
        /// </summary>
        public string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToBase64String(randomBytes);
        }   

        /// <summary>
        /// Validate Refresh Token. Using a token that was already rotated means that
        /// somebody else has a copy, so every session of the user is revoked.
        /// </summary>
        public async Task<Guid?> ValidateRefreshToken(string refreshToken)
        {
            var storedToken = await _refreshTokenRepository.GetByTokenAsync(HashRefreshToken(refreshToken));

            if (storedToken == null)
            {
                _logger.LogInformation("Refresh token no encontrado");
                return null;
            }

            if (storedToken.IsRevoked)
            {
                _logger.LogWarning("Se intento usar un refresh token revocado del usuario {UserId}", storedToken.UserId);
                return null;
            }

            if (storedToken.ExpiryDate < DateTime.UtcNow)
            {
                _logger.LogInformation("Refresh token expirado del usuario {UserId}", storedToken.UserId);
                return null;
            }

            // La app puede reintentar con el token viejo si la red se corto antes de recibir el nuevo
            var gracePeriod = TimeSpan.FromSeconds(_tokenSettings.RefreshTokenGraceSeconds);
            if (storedToken.RotatedAt is { } rotatedAt && DateTime.UtcNow - rotatedAt > gracePeriod)
            {
                _logger.LogWarning("Se reutilizo un refresh token ya rotado; se revocan las sesiones del usuario {UserId}", storedToken.UserId);
                await _refreshTokenRepository.RevokeAllAsync(storedToken.UserId);
                return null;
            }

            return storedToken.UserId;
        }

        /// <summary>
        /// Only the SHA-256 hash of a refresh token is stored, so a leaked database
        /// does not expose tokens that can be used against refresh-token.
        /// </summary>
        private static string HashRefreshToken(string refreshToken) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));


        /// <summary>
        /// Store a new Refresh Token. Each sign-in keeps its own row, so a new device
        /// does not close the session of the others.
        /// </summary>
        public async Task StoreRefreshToken(Guid userId, string refreshToken)
        {
            await _refreshTokenRepository.DeleteExpiredAsync(userId);
            await _refreshTokenRepository.AddAsync(NewRefreshToken(userId, refreshToken));
            await _unitOfWork.CompleteAsync();
        }

        /// <summary>
        /// Replace the Refresh Token that was just used with a new one
        /// </summary>
        public async Task RotateRefreshToken(string usedRefreshToken, string newRefreshToken)
        {
            var used = await _refreshTokenRepository.GetByTokenAsync(HashRefreshToken(usedRefreshToken))
                       ?? throw new InvalidOperationException("El refresh token a rotar no existe");

            await _refreshTokenRepository.DeleteExpiredAsync(used.UserId);

            // Se conserva la primera fecha para que el margen de reintento no se extienda
            used.RotatedAt ??= DateTime.UtcNow;
            await _refreshTokenRepository.AddAsync(NewRefreshToken(used.UserId, newRefreshToken));
            await _unitOfWork.CompleteAsync();
        }

        private AuthUserRefreshToken NewRefreshToken(Guid userId, string refreshToken) => new()
        {
            UserId = userId,
            Token = HashRefreshToken(refreshToken),
            ExpiryDate = DateTime.UtcNow.AddDays(_tokenSettings.RefreshTokenDays)
        };

        /// <summary>
        /// Revoke Refresh Token (Logout)
        /// </summary>
        public async Task RevokeRefreshToken(string refreshToken)
        {
            var existingToken = await _refreshTokenRepository.GetByTokenAsync(HashRefreshToken(refreshToken));

            if (existingToken != null)
            {
                existingToken.IsRevoked = true;
                await _unitOfWork.CompleteAsync();
            }
        }
    }
}

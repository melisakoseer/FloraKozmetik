using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FloraKozmetik.Models;
using Microsoft.IdentityModel.Tokens;

namespace FloraKozmetik.Services
{
    // JWT (JSON Web Token) üretir. Token üç parçadan oluşur: header.payload.signature
    // - payload'da kullanıcı bilgileri (claim'ler) vardır; şifreli DEĞİL, sadece imzalıdır.
    //   Bu yüzden token'a asla şifre gibi gizli bilgi koymuyoruz.
    // - signature, sunucudaki gizli anahtarla (Jwt:Key) atılır. Biri payload'ı değiştirirse imza tutmaz
    //   ve sunucu token'ı reddeder.
    public class TokenService
    {
        private readonly IConfiguration _config;

        public TokenService(IConfiguration config)
        {
            _config = config;
        }

        public (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, IList<string> roles)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),   // controller'da User.FindFirstValue(ClaimTypes.NameIdentifier) ile okunur
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // her token'a benzersiz kimlik
            };

            // Roller token'a eklenir; [Authorize(Roles = "Admin")] bunları kontrol eder.
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var minutes = _config.GetValue("Jwt:ExpiresInMinutes", 60);
            var expiresAt = DateTime.UtcNow.AddMinutes(minutes);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LabADN.Core.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LabADN.Core.Infrastructure;

public class JwtService
{
    private readonly JwtSettings _cfg;
    public JwtService(IOptions<JwtSettings> cfg) => _cfg = cfg.Value;

    public string CreateToken(int usuarioId, string usuario, string rol, string nombre)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario),
            new Claim("uid", usuarioId.ToString()),
            new Claim(ClaimTypes.Name, nombre),
            new Claim(ClaimTypes.Role, rol)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_cfg.Issuer, _cfg.Audience, claims,
            expires: DateTime.UtcNow.AddMinutes(_cfg.ExpiresMinutes), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

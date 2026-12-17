using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Configuration;

namespace MoldLifeSys.Web.Services;

public interface IJwtTokenService
{
    /// <summary>颁发 Token。</summary>
    (string Token, DateTime ExpiresAt) Issue(UserInfoDto user);

    /// <summary>从 Token 中解析用户 Id（仅用于日志记录场景）。</summary>
    int? TryGetUserId(ClaimsPrincipal principal);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _opts;
    public JwtTokenService(IOptions<JwtOptions> opts) => _opts = opts.Value;

    public (string Token, DateTime ExpiresAt) Issue(UserInfoDto user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_opts.ExpireMinutes);
        var claims = new[]
        {
            new Claim("uid", user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Account),
            new Claim("account", user.Account),
            new Claim("name", user.UserName),
            new Claim("role", user.Role.ToString()),
            new Claim(ClaimTypes.Role, UserRole.NameOf(user.Role)),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);
        var tokenStr = new JwtSecurityTokenHandler().WriteToken(token);
        return (tokenStr, expiresAt);
    }

    public int? TryGetUserId(ClaimsPrincipal principal)
    {
        var idStr = principal?.FindFirst("uid")?.Value;
        return int.TryParse(idStr, out var id) ? id : null;
    }
}

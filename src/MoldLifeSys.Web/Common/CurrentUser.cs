using System.Security.Claims;

namespace MoldLifeSys.Web.Common;

/// <summary>
/// 当前请求的登录用户信息（从 JWT Claims 解析）。
/// </summary>
public class CurrentUser
{
    public int Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Role { get; set; }
    public string? IPAddress { get; set; }

    public bool IsAdmin => Role == 1 || Role == 2;
    public bool CanCreateMold => Role == 2 || Role == 1;

    public static CurrentUser? FromClaimsPrincipal(ClaimsPrincipal? principal, string? ipAddress = null)
    {
        if (principal?.Identity?.IsAuthenticated != true) return null;
        var idStr = principal.FindFirst("uid")?.Value;
        var account = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                   ?? principal.FindFirst("account")?.Value;
        var userName = principal.FindFirst("name")?.Value;
        var roleStr = principal.FindFirst("role")?.Value
                   ?? principal.FindFirst(ClaimTypes.Role)?.Value;

        if (!int.TryParse(idStr, out var id) || account is null) return null;
        int.TryParse(roleStr, out var role);
        return new CurrentUser
        {
            Id = id,
            Account = account,
            UserName = userName ?? account,
            Role = role,
            IPAddress = ipAddress,
        };
    }
}

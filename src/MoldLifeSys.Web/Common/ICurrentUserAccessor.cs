using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MoldLifeSys.Web.Common;

/// <summary>当前登录用户访问器（Scoped，每请求一个）。</summary>
public interface ICurrentUserAccessor
{
    CurrentUser? User { get; }
    int UserIdOrThrow();
    CurrentUser RequireAdmin();
    string? GetIPAddress();
}

public class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _http;
    private readonly Lazy<CurrentUser?> _lazy;

    public CurrentUserAccessor(IHttpContextAccessor http)
    {
        _http = http;
        _lazy = new Lazy<CurrentUser?>(() =>
        {
            var ip = GetIPAddress();
            return CurrentUser.FromClaimsPrincipal(_http.HttpContext?.User, ip);
        });
    }

    public CurrentUser? User => _lazy.Value;

    public int UserIdOrThrow()
        => User?.Id ?? throw new UnauthorizedException();

    public CurrentUser RequireAdmin()
    {
        var u = User ?? throw new UnauthorizedException();
        if (!u.IsAdmin) throw new ForbiddenException("仅管理员可执行此操作");
        return u;
    }

    public string? GetIPAddress()
    {
        var ctx = _http.HttpContext;
        if (ctx is null) return null;
        // 反向代理场景优先取 X-Forwarded-For
        var fwd = ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(fwd))
            return fwd.Split(',')[0].Trim();
        return ctx.Connection.RemoteIpAddress?.ToString();
    }
}

public static class CurrentUserAccessorExtensions
{
    public static IServiceCollection AddHttpContextAccessorIfNeeded(this IServiceCollection services)
    {
        // AddControllersWithViews 已注册 IHttpContextAccessor；如未注册则手动加。
        return services;
    }
}

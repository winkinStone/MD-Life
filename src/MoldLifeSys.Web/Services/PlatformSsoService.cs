using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Shared.Security;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Configuration;

namespace MoldLifeSys.Web.Services;

public interface IPlatformSsoService
{
    Task<PlatformSsoLoginResult> LoginAsync(string ticket, string? ip);
    string BuildPlatformLoginUrl(string? returnUrl, bool useInternalAddress = false);
    string BuildPlatformHomeUrl();
}

public sealed class PlatformSsoLoginResult
{
    public LoginResponse Login { get; init; } = new();
    public string ReturnUrl { get; init; } = "/mobile";
}

public sealed class PlatformSsoTicket
{
    public int Version { get; set; }
    public long PlatformUserId { get; set; }
    public string Account { get; set; } = string.Empty;
    public string? EmployeeNo { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? DingTalkUserId { get; set; }
    public string PlatformRole { get; set; } = string.Empty;
    public string ReturnUrl { get; set; } = "/mobile";
    public long IssuedAt { get; set; }
    public long ExpiresAt { get; set; }
    public string Nonce { get; set; } = string.Empty;
}

public class PlatformSsoService : IPlatformSsoService
{
    private const int TicketVersion = 1;
    private readonly MoldLifeDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly ILoginLogService _loginLog;
    private readonly IMemoryCache _cache;
    private readonly PlatformSsoOptions _options;

    public PlatformSsoService(
        MoldLifeDbContext db,
        IJwtTokenService jwt,
        ILoginLogService loginLog,
        IMemoryCache cache,
        IOptions<PlatformSsoOptions> options)
    {
        _db = db;
        _jwt = jwt;
        _loginLog = loginLog;
        _cache = cache;
        _options = options.Value;
    }

    public string BuildPlatformLoginUrl(string? returnUrl, bool useInternalAddress = false)
    {
        var platformSsoUrl = useInternalAddress ? _options.InternalPlatformSsoUrl : _options.PlatformSsoUrl;
        var configKey = useInternalAddress ? "Sso:InternalPlatformSsoUrl" : "Sso:PlatformSsoUrl";
        if (string.IsNullOrWhiteSpace(platformSsoUrl))
            throw new InvalidOperationException($"未配置 {configKey}");

        var separator = platformSsoUrl.Contains('?') ? "&" : "?";
        return platformSsoUrl + separator + "returnUrl=" + Uri.EscapeDataString(NormalizeReturnUrl(returnUrl));
    }

    public string BuildPlatformHomeUrl()
    {
        if (!Uri.TryCreate(_options.PlatformSsoUrl, UriKind.Absolute, out var platformSsoUri))
            throw new InvalidOperationException("未配置有效的 Sso:PlatformSsoUrl");

        return new Uri(platformSsoUri, "/").AbsoluteUri;
    }

    public async Task<PlatformSsoLoginResult> LoginAsync(string ticket, string? ip)
    {
        var payload = VerifyTicket(ticket);
        var cacheKey = "mold-life-sso-ticket:" + payload.Nonce;
        if (_cache.TryGetValue(cacheKey, out _))
            throw new UnauthorizedException("单点登录票据已使用，请从平台重新进入");

        _cache.Set(cacheKey, true, TimeSpan.FromSeconds(Math.Max(1, payload.ExpiresAt - DateTimeOffset.UtcNow.ToUnixTimeSeconds())));

        var account = payload.Account.Trim();
        var userName = payload.UserName.Trim();
        var employeeNo = NormalizeOptional(payload.EmployeeNo, 50, "工号");
        var department = NormalizeOptional(payload.Department, 200, "部门");
        var dingTalkUserId = NormalizeOptional(payload.DingTalkUserId, 100, "钉钉用户 ID");
        ValidateRequired(account, 50, "账号");
        ValidateRequired(userName, 50, "姓名");

        var user = await _db.SysUsers.FirstOrDefaultAsync(x => x.PlatformUserId == payload.PlatformUserId);
        if (user is null)
        {
            user = await _db.SysUsers.FirstOrDefaultAsync(x => x.Account == account);
            if (user is not null && user.PlatformUserId.HasValue && user.PlatformUserId.Value != payload.PlatformUserId)
                throw new ForbiddenException("该工号已绑定其他平台用户，无法自动登录");
        }
        else if (!string.Equals(user.Account, account, StringComparison.OrdinalIgnoreCase))
        {
            var accountConflict = await _db.SysUsers.AnyAsync(x => x.Account == account && x.Id != user.Id);
            if (accountConflict)
                throw new ForbiddenException("平台工号已被其他模具系统账号占用，无法自动登录");
            user.Account = account;
        }

        if (user is null)
        {
            var (salt, hash) = PasswordHasher.Create(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            user = new SysUser
            {
                Account = account,
                UserName = userName,
                PasswordSalt = salt,
                PasswordHash = hash,
                Role = MapRole(payload.PlatformRole),
                IsEnabled = true,
                PlatformUserId = payload.PlatformUserId,
                EmployeeNo = employeeNo,
                DingTalkUserId = dingTalkUserId,
                Department = department,
                Remark = "平台单点登录同步",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow,
            };
            _db.SysUsers.Add(user);
        }
        else
        {
            if (!user.IsEnabled)
                throw new ForbiddenException("该用户已被禁用");

            user.PlatformUserId = payload.PlatformUserId;
            user.EmployeeNo = employeeNo;
            user.UserName = userName;
            user.DingTalkUserId = dingTalkUserId;
            user.Department = department;
            user.Role = MapRole(payload.PlatformRole);
            user.UpdatedAt = DateTime.UtcNow;
            user.LastLoginAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        var userInfo = new UserInfoDto
        {
            Id = user.Id,
            Account = user.Account,
            UserName = user.UserName,
            Role = user.Role,
            RoleName = UserRole.NameOf(user.Role),
        };
        var (token, expiresAt) = _jwt.Issue(userInfo);
        await _loginLog.LogAsync(user.Account, "PlatformSso", true, ip, $"平台用户ID={payload.PlatformUserId}");

        return new PlatformSsoLoginResult
        {
            Login = new LoginResponse { Token = token, ExpiresAt = expiresAt, User = userInfo },
            ReturnUrl = NormalizeReturnUrl(payload.ReturnUrl),
        };
    }

    private PlatformSsoTicket VerifyTicket(string ticket)
    {
        if (string.IsNullOrWhiteSpace(_options.SharedSecret) || _options.SharedSecret.Length < 32)
            throw new InvalidOperationException("未配置有效的 Sso:SharedSecret");

        var parts = ticket.Split('.', 2);
        if (parts.Length != 2)
            throw new UnauthorizedException("单点登录票据格式无效");

        byte[] payloadBytes;
        byte[] signature;
        try
        {
            payloadBytes = FromBase64Url(parts[0]);
            signature = FromBase64Url(parts[1]);
        }
        catch (FormatException)
        {
            throw new UnauthorizedException("单点登录票据格式无效");
        }

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(_options.SharedSecret), Encoding.UTF8.GetBytes(parts[0]));
        if (signature.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(signature, expected))
            throw new UnauthorizedException("单点登录票据签名无效");

        PlatformSsoTicket? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PlatformSsoTicket>(payloadBytes, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
        }
        catch (JsonException)
        {
            throw new UnauthorizedException("单点登录票据内容无效");
        }

        if (payload is null || payload.Version != TicketVersion || payload.PlatformUserId <= 0 || string.IsNullOrWhiteSpace(payload.Nonce))
            throw new UnauthorizedException("单点登录票据内容无效");

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (payload.IssuedAt > now + 60 || payload.ExpiresAt <= now || payload.ExpiresAt - payload.IssuedAt > 300)
            throw new UnauthorizedException("单点登录票据已过期，请从平台重新进入");

        return payload;
    }

    private static int MapRole(string? platformRole) => platformRole?.Trim().ToLowerInvariant() switch
    {
        "admin" => UserRole.Admin,
        "editor" => UserRole.Authorized,
        _ => UserRole.Operator,
    };

    private static void ValidateRequired(string value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new BadRequestException($"平台{fieldName}无效");
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new BadRequestException($"平台{fieldName}过长");
        return normalized;
    }

    private static string NormalizeReturnUrl(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value)
            && value.StartsWith("/", StringComparison.Ordinal)
            && !value.StartsWith("//", StringComparison.Ordinal)
            && !value.Contains('\\'))
        {
            return value;
        }

        return "/mobile";
    }

    private static byte[] FromBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 = (base64.Length % 4) switch
        {
            0 => base64,
            2 => base64 + "==",
            3 => base64 + "=",
            _ => throw new FormatException(),
        };
        return Convert.FromBase64String(base64);
    }
}

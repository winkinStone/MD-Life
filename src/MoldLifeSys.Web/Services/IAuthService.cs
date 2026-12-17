using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Shared.Security;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IAuthService
{
    Task EnsureDefaultAdminAsync();
    Task<LoginResponse> LoginAsync(LoginRequest req, string? ip);
    Task ChangePasswordAsync(int userId, string oldPassword, string newPassword);
    /// <summary>高危操作密码校验。返回当前用户实体，校验失败抛 AppException。</summary>
    Task<SysUser> VerifyAdminPasswordAsync(int userId, string password);
}

public class AuthService : IAuthService
{
    private readonly MoldLifeDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly ILoginLogService _loginLog;

    public AuthService(MoldLifeDbContext db, IJwtTokenService jwt, ILoginLogService loginLog)
    {
        _db = db; _jwt = jwt; _loginLog = loginLog;
    }

    public async Task EnsureDefaultAdminAsync()
    {
        var admin = await _db.SysUsers.AsTracking().FirstOrDefaultAsync(x => x.Account == "admin");
        if (admin is null)
        {
            // 启动时若 admin 不存在，则用默认密码 admin@123 建立并加随机盐
            var (salt, hash) = PasswordHasher.Create("admin@123");
            _db.SysUsers.Add(new SysUser
            {
                Account = "admin",
                UserName = "系统管理员",
                PasswordHash = hash,
                PasswordSalt = salt,
                Role = UserRole.Admin,
                IsEnabled = true,
                Remark = "默认管理员，请立即修改密码",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync();
        }
        else if (string.IsNullOrEmpty(admin.PasswordSalt) ||
                 admin.PasswordHash == "0a3c4f1c8e2b6d4f1a3c5e7b9d1f3a5c" /* 旧占位 */)
        {
            // 旧占位哈希：用 admin@123 重新生成
            var (salt, hash) = PasswordHasher.Create("admin@123");
            admin.PasswordSalt = salt;
            admin.PasswordHash = hash;
            admin.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest req, string? ip)
    {
        var user = await _db.SysUsers.AsTracking().FirstOrDefaultAsync(x => x.Account == req.Account);
        var ok = false;
        string failMsg = "账号或密码错误";
        if (user is not null)
        {
            if (!user.IsEnabled)
            {
                failMsg = "账号已被禁用";
            }
            else if (PasswordHasher.Verify(req.Password, user.PasswordSalt, user.PasswordHash))
            {
                ok = true;
            }
        }

        await _loginLog.LogAsync(req.Account, "Login", ok, ip, ok ? null : failMsg);
        if (!ok) throw new BadRequestException(failMsg);

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var info = new UserInfoDto
        {
            Id = user.Id,
            Account = user.Account,
            UserName = user.UserName,
            Role = user.Role,
            RoleName = UserRole.NameOf(user.Role),
        };
        var (token, exp) = _jwt.Issue(info);
        return new LoginResponse { Token = token, ExpiresAt = exp, User = info };
    }

    public async Task ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        var user = await _db.SysUsers.AsTracking().FirstOrDefaultAsync(x => x.Id == userId)
            ?? throw new NotFoundException("用户不存在");
        if (!PasswordHasher.Verify(oldPassword, user.PasswordSalt, user.PasswordHash))
            throw new BadRequestException("原密码不正确");
        var (salt, hash) = PasswordHasher.Create(newPassword);
        user.PasswordSalt = salt;
        user.PasswordHash = hash;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<SysUser> VerifyAdminPasswordAsync(int userId, string password)
    {
        var user = await _db.SysUsers.AsTracking().FirstOrDefaultAsync(x => x.Id == userId)
            ?? throw new UnauthorizedException();
        if (!UserRole.CanAdmin(user.Role))
            throw new ForbiddenException("仅管理员/授权账号可执行高危操作");
        if (!PasswordHasher.Verify(password, user.PasswordSalt, user.PasswordHash))
            throw new BadRequestException("管理员密码校验失败");
        return user;
    }
}

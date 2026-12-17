using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Shared.Security;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IUserService
{
    Task<PagedResult<UserListItemDto>> ListAsync(string? keyword, int? role, bool? isEnabled,
        int pageIndex, int pageSize);
    Task<UserListItemDto> SaveAsync(UserSaveRequest req);
    Task DeleteAsync(int id);
    Task ResetPasswordAsync(int userId, string newPassword);
    Task<UserListItemDto?> GetByIdAsync(int id);
}

public class UserService : IUserService
{
    private readonly MoldLifeDbContext _db;

    public UserService(MoldLifeDbContext db) => _db = db;

    public async Task<PagedResult<UserListItemDto>> ListAsync(string? keyword, int? role, bool? isEnabled,
        int pageIndex, int pageSize)
    {
        var q = _db.SysUsers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
            q = q.Where(x => x.Account.Contains(keyword) || x.UserName.Contains(keyword));
        if (role.HasValue) q = q.Where(x => x.Role == role.Value);
        if (isEnabled.HasValue) q = q.Where(x => x.IsEnabled == isEnabled.Value);

        var total = await q.LongCountAsync();
        var items = await q.OrderByDescending(x => x.Id)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize)
            .Select(x => new UserListItemDto
            {
                Id = x.Id, Account = x.Account, UserName = x.UserName,
                Role = x.Role, RoleName = UserRole.NameOf(x.Role),
                IsEnabled = x.IsEnabled, Remark = x.Remark,
                CreatedAt = x.CreatedAt, LastLoginAt = x.LastLoginAt,
                IsPlatformUser = x.PlatformUserId.HasValue,
            }).ToListAsync();
        return new PagedResult<UserListItemDto>
        {
            PageIndex = pageIndex, PageSize = pageSize, Total = total, Items = items,
        };
    }

    public async Task<UserListItemDto> SaveAsync(UserSaveRequest req)
    {
        SysUser entity;
        if (req.Id is int id && id > 0)
        {
            entity = await _db.SysUsers.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("用户不存在");
            if (entity.PlatformUserId.HasValue)
                throw new BadRequestException("平台同步的用户信息请在外部平台修改");
            if (entity.Account != req.Account)
            {
                if (await _db.SysUsers.AnyAsync(x => x.Account == req.Account))
                    throw new BadRequestException("账号已存在");
                entity.Account = req.Account;
            }
            entity.UserName = req.UserName;
            entity.Role = req.Role;
            entity.IsEnabled = req.IsEnabled;
            entity.Remark = req.Remark;
            if (!string.IsNullOrWhiteSpace(req.Password))
            {
                var (salt, hash) = PasswordHasher.Create(req.Password);
                entity.PasswordSalt = salt;
                entity.PasswordHash = hash;
            }
            entity.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            if (await _db.SysUsers.AnyAsync(x => x.Account == req.Account))
                throw new BadRequestException("账号已存在");
            if (string.IsNullOrWhiteSpace(req.Password))
                throw new BadRequestException("新增用户必须填写密码");
            var (salt, hash) = PasswordHasher.Create(req.Password);
            entity = new SysUser
            {
                Account = req.Account,
                UserName = req.UserName,
                PasswordSalt = salt,
                PasswordHash = hash,
                Role = req.Role,
                IsEnabled = req.IsEnabled,
                Remark = req.Remark,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _db.SysUsers.Add(entity);
        }
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        { throw new BadRequestException("账号已存在"); }

        return new UserListItemDto
        {
            Id = entity.Id, Account = entity.Account, UserName = entity.UserName,
            Role = entity.Role, RoleName = UserRole.NameOf(entity.Role),
            IsEnabled = entity.IsEnabled, Remark = entity.Remark,
            CreatedAt = entity.CreatedAt, LastLoginAt = entity.LastLoginAt,
            IsPlatformUser = entity.PlatformUserId.HasValue,
        };
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.SysUsers.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException("用户不存在");
        if (entity.Account == "admin")
            throw new BadRequestException("默认管理员账号不可删除");
        if (entity.PlatformUserId.HasValue)
            throw new BadRequestException("平台同步的用户不可在本系统删除，请前往外部平台操作");
        _db.SysUsers.Remove(entity);
        await _db.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(int userId, string newPassword)
    {
        var entity = await _db.SysUsers.FirstOrDefaultAsync(x => x.Id == userId)
            ?? throw new NotFoundException("用户不存在");
        if (entity.PlatformUserId.HasValue)
            throw new BadRequestException("平台同步的用户密码请在外部平台修改");
        if (string.IsNullOrWhiteSpace(newPassword))
            throw new BadRequestException("新密码不能为空");
        var (salt, hash) = PasswordHasher.Create(newPassword);
        entity.PasswordSalt = salt;
        entity.PasswordHash = hash;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<UserListItemDto?> GetByIdAsync(int id)
    {
        var x = await _db.SysUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (x is null) return null;
        return new UserListItemDto
        {
            Id = x.Id, Account = x.Account, UserName = x.UserName,
            Role = x.Role, RoleName = UserRole.NameOf(x.Role),
            IsEnabled = x.IsEnabled, Remark = x.Remark,
            CreatedAt = x.CreatedAt, LastLoginAt = x.LastLoginAt,
            IsPlatformUser = x.PlatformUserId.HasValue,
        };
    }
}

namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 系统用户角色。
/// </summary>
public static class UserRole
{
    public const int Operator = 0;   // 普通用户（操作工，可执行上机/下机/维修确认）
    public const int Admin = 1;      // 管理员（含高危操作权限）
    public const int Authorized = 2; // 授权账号（可建档，可执行管理员操作）

    public static readonly IReadOnlyDictionary<int, string> All = new Dictionary<int, string>
    {
        [Operator]   = "普通用户",
        [Admin]      = "管理员",
        [Authorized] = "授权账号",
    };

    public static string NameOf(int role) => All.TryGetValue(role, out var n) ? n : $"未知({role})";

    /// <summary>是否具备管理员权限（管理员 + 授权账号）。</summary>
    public static bool CanAdmin(int role) => role == Admin || role == Authorized;
}

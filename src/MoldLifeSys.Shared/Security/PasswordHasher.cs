using System.Security.Cryptography;
using System.Text;

namespace MoldLifeSys.Shared.Security;

/// <summary>
/// 密码哈希工具：MD5(UTF8(Salt + Password)) -> 16 进制小写 32 字符。
/// 与 SQL Server HASHBYTES('MD5', CAST(salt AS varchar)+CAST(pwd AS varchar)) 结果一致
/// （当盐与密码均为 ASCII 时）。
/// </summary>
public static class PasswordHasher
{
    private static readonly char[] SaltChars =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".ToCharArray();

    private const int SaltLength = 16;

    /// <summary>生成 16 位随机盐（ASCII 字母数字）。</summary>
    public static string GenerateSalt(int length = SaltLength)
    {
        var bytes = RandomNumberGenerator.GetBytes(length);
        var sb = new StringBuilder(length);
        for (int i = 0; i < length; i++)
            sb.Append(SaltChars[bytes[i] % SaltChars.Length]);
        return sb.ToString();
    }

    /// <summary>计算 MD5(Salt + Password) 的 16 进制小写字符串。</summary>
    public static string Hash(string password, string salt)
    {
        if (password is null) password = string.Empty;
        if (salt is null) salt = string.Empty;

        var input = salt + password;
        var bytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = MD5.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <summary>校验密码是否匹配。</summary>
    public static bool Verify(string password, string salt, string expectedHash)
        => Hash(password, salt).Equals(expectedHash, StringComparison.OrdinalIgnoreCase);

    /// <summary>生成新盐并返回盐+哈希。</summary>
    public static (string Salt, string Hash) Create(string password)
    {
        var salt = GenerateSalt();
        var hash = Hash(password, salt);
        return (salt, hash);
    }
}

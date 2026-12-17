using System.Security.Cryptography;
using System.Text;

namespace MoldLifeSys.Shared.Security;

/// <summary>
/// 数据库连接字符串 AES-256 对称加密/解密工具。
/// 加密后的密文以 "enc:" 前缀标识,可安全写入 appsettings.json,避免明文泄露。
///
/// 设计说明:
/// - 使用 PBKDF2-SHA256 从固定口令派生 32 字节密钥与 16 字节 IV,无需用户输入密码。
/// - 本方案主要防止连接字符串明文出现在配置文件中,避免被偶然浏览或随源码泄露;
///   并不抵御对程序集的反编译攻击。
/// </summary>
public static class ConnectionProtector
{
    private const string Prefix = "enc:";

    private const string Passphrase = "MoldLifeSys.ConnStr.v1";
    private const string Salt = "MoldLifeDb.Salt.2026";
    private const int Iterations = 10_000;

    private static readonly byte[] _key;
    private static readonly byte[] _iv;

    static ConnectionProtector()
    {
        // PBKDF2-SHA256 派生 32 字节密钥(AES-256)+ 16 字节 IV
        using var derive = new Rfc2898DeriveBytes(
            Encoding.UTF8.GetBytes(Passphrase),
            Encoding.UTF8.GetBytes(Salt),
            Iterations,
            HashAlgorithmName.SHA256);
        _key = derive.GetBytes(32);
        _iv = derive.GetBytes(16);
    }

    /// <summary>判断字符串是否为加密格式(以 enc: 开头)。</summary>
    public static bool IsEncrypted(string? value)
        => value is not null && value.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>解密字符串;若不是加密格式则原样返回。</summary>
    public static string Decrypt(string? value)
    {
        if (string.IsNullOrEmpty(value) || !IsEncrypted(value))
            return value ?? string.Empty;

        var cipherBase64 = value.Substring(Prefix.Length);
        var cipherBytes = Convert.FromBase64String(cipherBase64);
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }

    /// <summary>加密字符串并加 enc: 前缀。</summary>
    public static string Encrypt(string plain)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plain);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        return Prefix + Convert.ToBase64String(cipherBytes);
    }
}

using MoldLifeSys.Shared.Security;
using Xunit;

namespace MoldLifeSys.Tests;

/// <summary>
/// 密码哈希工具单元测试。覆盖 [PasswordHasher](../../src/MoldLifeSys.Shared/Security/PasswordHasher.cs)。
/// </summary>
public class PasswordHasherTests
{
    [Fact]
    public void GenerateSalt_DefaultLength_Is16Chars()
    {
        var salt = PasswordHasher.GenerateSalt();
        Assert.Equal(16, salt.Length);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(32)]
    public void GenerateSalt_CustomLength_ReturnsCorrectLength(int length)
    {
        var salt = PasswordHasher.GenerateSalt(length);
        Assert.Equal(length, salt.Length);
    }

    [Fact]
    public void GenerateSalt_OnlyContainsAlphanumeric()
    {
        var salt = PasswordHasher.GenerateSalt(100);
        Assert.All(salt, c => Assert.True(
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'),
            $"非法字符: {c}"));
    }

    [Fact]
    public void GenerateSalt_ReturnsRandomEachTime()
    {
        var s1 = PasswordHasher.GenerateSalt();
        var s2 = PasswordHasher.GenerateSalt();
        Assert.NotEqual(s1, s2);
    }

    [Fact]
    public void Hash_SameInputSameSalt_ReturnsSameHash()
    {
        var salt = PasswordHasher.GenerateSalt();
        var h1 = PasswordHasher.Hash("admin@123", salt);
        var h2 = PasswordHasher.Hash("admin@123", salt);
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Hash_DifferentSalt_ProducesDifferentHash()
    {
        var s1 = PasswordHasher.GenerateSalt();
        var s2 = PasswordHasher.GenerateSalt();
        var h1 = PasswordHasher.Hash("admin@123", s1);
        var h2 = PasswordHasher.Hash("admin@123", s2);
        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Hash_DifferentPassword_ProducesDifferentHash()
    {
        var salt = PasswordHasher.GenerateSalt();
        var h1 = PasswordHasher.Hash("password1", salt);
        var h2 = PasswordHasher.Hash("password2", salt);
        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Hash_Returns32CharLowercaseHex()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("admin@123", salt);
        Assert.Equal(32, hash.Length);
        Assert.All(hash, c => Assert.True(c >= '0' && c <= '9' || c >= 'a' && c <= 'f',
            $"非小写十六进制字符: {c}"));
    }

    [Fact]
    public void Hash_EmptyPassword_ReturnsValidHash()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("", salt);
        Assert.Equal(32, hash.Length);
    }

    [Fact]
    public void Hash_NullPassword_TreatedAsEmpty()
    {
        var salt = PasswordHasher.GenerateSalt();
        var h1 = PasswordHasher.Hash(null!, salt);
        var h2 = PasswordHasher.Hash("", salt);
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Hash_NullSalt_TreatedAsEmpty()
    {
        var h1 = PasswordHasher.Hash("password", null!);
        var h2 = PasswordHasher.Hash("password", "");
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Hash_ChinesePassword_ProducesValidHash()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("密码123", salt);
        Assert.Equal(32, hash.Length);
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("admin@123", salt);
        Assert.True(PasswordHasher.Verify("admin@123", salt, hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("admin@123", salt);
        Assert.False(PasswordHasher.Verify("wrong", salt, hash));
    }

    [Fact]
    public void Verify_DifferentSalt_ReturnsFalse()
    {
        var s1 = PasswordHasher.GenerateSalt();
        var s2 = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("admin@123", s1);
        Assert.False(PasswordHasher.Verify("admin@123", s2, hash));
    }

    [Fact]
    public void Verify_HashCaseInsensitive_ReturnsTrue()
    {
        var salt = PasswordHasher.GenerateSalt();
        var hash = PasswordHasher.Hash("admin@123", salt);
        var upperHash = hash.ToUpperInvariant();
        Assert.True(PasswordHasher.Verify("admin@123", salt, upperHash));
    }

    [Fact]
    public void Create_ReturnsValidSaltAndHash()
    {
        var (salt, hash) = PasswordHasher.Create("admin@123");
        Assert.Equal(16, salt.Length);
        Assert.Equal(32, hash.Length);
        Assert.True(PasswordHasher.Verify("admin@123", salt, hash));
    }
}

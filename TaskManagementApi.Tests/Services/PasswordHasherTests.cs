using TaskManagementApi.Services;
using Xunit;

namespace TaskManagementApi.Tests.Services;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ProducesDifferentHashesForSamePassword_DueToRandomSalt()
    {
        var hash1 = PasswordHasher.Hash("Password123!");
        var hash2 = PasswordHasher.Hash("Password123!");

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Hash_ProducesValueContainingSaltAndKeySeparatedByDot()
    {
        var hash = PasswordHasher.Hash("Password123!");

        var parts = hash.Split('.');
        Assert.Equal(2, parts.Length);
        Assert.NotEmpty(parts[0]);
        Assert.NotEmpty(parts[1]);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var hash = PasswordHasher.Hash("CorrectHorseBatteryStaple");

        Assert.True(PasswordHasher.Verify("CorrectHorseBatteryStaple", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForIncorrectPassword()
    {
        var hash = PasswordHasher.Hash("CorrectHorseBatteryStaple");

        Assert.False(PasswordHasher.Verify("WrongPassword", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForTamperedHash()
    {
        var hash = PasswordHasher.Hash("SomePassword1");
        var tampered = hash[..^2] + "xx";

        Assert.False(PasswordHasher.Verify("SomePassword1", tampered));
    }

    [Theory]
    [InlineData("not-a-valid-hash")]
    [InlineData("")]
    [InlineData("only.one.dot.too.many.parts")]
    public void Verify_ReturnsFalse_ForMalformedStoredHash(string malformed)
    {
        Assert.False(PasswordHasher.Verify("AnyPassword1", malformed));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenSaltOrKeyIsNotValidBase64()
    {
        Assert.False(PasswordHasher.Verify("AnyPassword1", "not-base64!.also-not-base64!"));
    }
}

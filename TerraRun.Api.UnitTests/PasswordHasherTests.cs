using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ShouldCreateBCryptHash()
    {
        var hasher = new BCryptPasswordHasher();

        var hash = hasher.Hash("password123");

        Assert.NotEqual("password123", hash);
        Assert.True(hasher.IsHash(hash));
    }

    [Fact]
    public void Verify_ShouldReturnTrue_ForCorrectPassword()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.Hash("password123");

        var result = hasher.Verify("password123", hash);

        Assert.True(result);
    }

    [Fact]
    public void Verify_ShouldReturnFalse_ForWrongPassword()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.Hash("password123");

        var result = hasher.Verify("wrong-password", hash);

        Assert.False(result);
    }

    [Fact]
    public void Hash_ShouldUseDifferentSalt_ForSamePassword()
    {
        var hasher = new BCryptPasswordHasher();

        var firstHash = hasher.Hash("password123");
        var secondHash = hasher.Hash("password123");

        Assert.NotEqual(firstHash, secondHash);
        Assert.True(hasher.Verify("password123", firstHash));
        Assert.True(hasher.Verify("password123", secondHash));
    }
}

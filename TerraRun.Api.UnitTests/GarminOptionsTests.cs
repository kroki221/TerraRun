using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class GarminOptionsTests
{
    [Fact]
    public void IsOAuthConfigured_ShouldReturnFalse_WhenRequiredFieldsAreEmpty()
    {
        var options = new GarminOptions
        {
            ClientId = "client-id",
            ClientSecret = "",
            AuthorizationUrl = "https://example.com/authorize",
            TokenUrl = "https://example.com/token",
            CallbackUrl = "https://example.com/callback"
        };

        Assert.False(options.IsOAuthConfigured);
    }

    [Fact]
    public void IsOAuthConfigured_ShouldReturnTrue_WhenRequiredFieldsAreFilled()
    {
        var options = new GarminOptions
        {
            ClientId = "client-id",
            ClientSecret = "client-secret",
            AuthorizationUrl = "https://example.com/authorize",
            TokenUrl = "https://example.com/token",
            CallbackUrl = "https://example.com/callback"
        };

        Assert.True(options.IsOAuthConfigured);
    }
}

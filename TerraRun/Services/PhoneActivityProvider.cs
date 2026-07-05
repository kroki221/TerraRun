using TerraRun.Models;

namespace TerraRun.Services;

public interface IPhoneActivityService
{
    Task<PhoneActivitySnapshot> GetCurrentActivityAsync();
}

public static class PhoneActivityProvider
{
    public static IPhoneActivityService Current { get; } = Create();

    private static IPhoneActivityService Create()
    {
        return new UnknownPhoneActivityService();
    }
}

internal sealed class UnknownPhoneActivityService : IPhoneActivityService
{
    public Task<PhoneActivitySnapshot> GetCurrentActivityAsync()
    {
        return Task.FromResult(new PhoneActivitySnapshot("unknown", 0));
    }
}

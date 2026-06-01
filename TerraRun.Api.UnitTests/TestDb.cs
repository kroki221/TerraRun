using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;

namespace TerraRun.Api.UnitTests;

internal static class TestDb
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new ApplicationDbContext(options);
    }
}

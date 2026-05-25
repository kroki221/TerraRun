namespace TerraRun.Api.Services;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
    bool IsHash(string value);
}

public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }
 
    public bool Verify(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }

    public bool IsHash(string value)
    {
        return value.StartsWith("$2a$") ||
               value.StartsWith("$2b$") ||
               value.StartsWith("$2x$") ||
               value.StartsWith("$2y$");
    }
}

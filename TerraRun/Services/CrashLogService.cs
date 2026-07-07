using System.Text;

namespace TerraRun.Services;

public static class CrashLogService
{
    private const string CrashFileName = "last-crash.txt";

    private static string CrashFilePath => Path.Combine(FileSystem.AppDataDirectory, CrashFileName);

    public static void Save(Exception exception)
    {
        try
        {
            var text = new StringBuilder()
                .AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                .AppendLine(exception.GetType().FullName)
                .AppendLine(exception.Message)
                .AppendLine(exception.StackTrace)
                .ToString();

            File.WriteAllText(CrashFilePath, text);
        }
        catch
        {
            // Avoid throwing while handling a crash.
        }
    }

    public static string? Read()
    {
        try
        {
            return File.Exists(CrashFilePath)
                ? File.ReadAllText(CrashFilePath)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public static void Clear()
    {
        try
        {
            if (File.Exists(CrashFilePath))
                File.Delete(CrashFilePath);
        }
        catch
        {
            // Best effort only.
        }
    }
}

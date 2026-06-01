internal sealed record LoadTestOptions(
    int Users,
    int DurationSeconds,
    int WarmupSeconds,
    string BaseUrl)
{
    public static LoadTestOptions Parse(string[] args)
    {
        return new LoadTestOptions(
            Users: ReadInt(args, "--users", 200),
            DurationSeconds: ReadInt(args, "--duration", 30),
            WarmupSeconds: ReadInt(args, "--warmup", 5),
            BaseUrl: ReadString(args, "--url", "http://127.0.0.1:5055"));
    }

    private static int ReadInt(string[] args, string name, int defaultValue)
    {
        var value = ReadString(args, name, defaultValue.ToString());
        return int.TryParse(value, out var parsed) ? parsed : defaultValue;
    }

    private static string ReadString(string[] args, string name, string defaultValue)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : defaultValue;
    }
}

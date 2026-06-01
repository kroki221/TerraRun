internal sealed record LoadTestOptions(
    int Users,
    int DurationSeconds,
    int WarmupSeconds,
    string BaseUrl,
    string Mode,
    int UserId)
{
    public bool UseMockBackend => string.Equals(Mode, "mock", StringComparison.OrdinalIgnoreCase);
    public bool UseRealBackend => string.Equals(Mode, "real", StringComparison.OrdinalIgnoreCase);

    public static LoadTestOptions Parse(string[] args)
    {
        var mode = ReadString(args, "--mode", "mock").ToLowerInvariant();

        return new LoadTestOptions(
            Users: ReadInt(args, "--users", 200),
            DurationSeconds: ReadInt(args, "--duration", 30),
            WarmupSeconds: ReadInt(args, "--warmup", 5),
            BaseUrl: ReadString(args, "--url", mode == "real" ? "http://130.193.54.127:5000" : "http://127.0.0.1:5055"),
            Mode: mode,
            UserId: ReadInt(args, "--user-id", 1));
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

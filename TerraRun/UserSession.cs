namespace TerraRun;

public static class UserSession
{
    private const string UserIdKey = "user_session_id";
    private const string UserNameKey = "user_session_name";
    private const string UserEmailKey = "user_session_email";

    public static int? LoggedInUserId { get; set; }
    public static string UserName { get; set; } = string.Empty;
    public static string UserEmail { get; set; } = string.Empty;

    public static bool IsLoggedIn => LoggedInUserId.HasValue;

    public static void Load()
    {
        var userId = Preferences.Default.Get(UserIdKey, 0);
        LoggedInUserId = userId > 0 ? userId : null;
        UserName = Preferences.Default.Get(UserNameKey, string.Empty);
        UserEmail = Preferences.Default.Get(UserEmailKey, string.Empty);
    }

    public static void Save(int userId, string userName, string email)
    {
        LoggedInUserId = userId;
        UserName = userName;
        UserEmail = email;

        Preferences.Default.Set(UserIdKey, userId);
        Preferences.Default.Set(UserNameKey, userName);
        Preferences.Default.Set(UserEmailKey, email);
    }

    public static void Clear()
    {
        LoggedInUserId = null;
        UserName = string.Empty;
        UserEmail = string.Empty;

        Preferences.Default.Remove(UserIdKey);
        Preferences.Default.Remove(UserNameKey);
        Preferences.Default.Remove(UserEmailKey);
    }
}

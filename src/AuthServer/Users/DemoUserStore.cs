namespace AuthServer.Users;

// کاربر نمونه. ⚠️ رمز عبور به صورت متن ساده فقط برای سادگی این دموست؛
// در پروژه واقعی حتماً از ASP.NET Core Identity (هش رمز) استفاده کنید.
public sealed record DemoUser(
    string Id,
    string Username,
    string Password,
    string Name,
    string Email,
    string Role);

public sealed class DemoUserStore
{
    private static readonly DemoUser[] Users =
    [
        new("1", "alice", "Passw0rd!", "Alice Wonderland", "alice@example.com", "admin"),
        new("2", "bob",   "Passw0rd!", "Bob Builder",      "bob@example.com",   "user"),
    ];

    public DemoUser? Validate(string username, string password)
        => Users.FirstOrDefault(u =>
            string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase) &&
            u.Password == password);

    public DemoUser? FindById(string id)
        => Users.FirstOrDefault(u => u.Id == id);
}

namespace Apazone.Domain.Apps;

public enum AppPlatform { Android, Windows }
public enum AppState { Draft, InReview, Published, Revoked }

public sealed class StoreApp
{
    public Guid Id { get; private set; }
    public Guid PublisherId { get; private set; }
    public AppPlatform Platform { get; private set; }
    public string Identity { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Summary { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Category { get; private set; } = "";
    public AppState State { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] Version { get; private set; } = [];
    private StoreApp() { }

    public static StoreApp Create(Guid publisherId, AppPlatform platform, string identity, string title, string summary, string category)
    {
        if (publisherId == Guid.Empty || !Enum.IsDefined(platform)) throw new ArgumentException("پلتفرم یا ناشر نامعتبر است.");
        identity = identity.Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(identity, @"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$") || identity.Length > 200)
            throw new ArgumentException("شناسه برنامه باید مانند ir.apazone.example باشد.");
        var app = new StoreApp { Id = Guid.NewGuid(), PublisherId = publisherId, Platform = platform, Identity = identity, CreatedAt = DateTime.UtcNow };
        app.Edit(title, summary, "", category);
        return app;
    }

    public void PublishExternal(string title,string summary,string description,string category)
    {
        // Metadata and a release are persisted in the same repository transaction.
        var prior=State;State=AppState.Draft;
        try{Edit(title,summary,description,category);State=AppState.Published;}
        catch{State=prior;throw;}
    }
    public void Revoke(){State=AppState.Revoked;UpdatedAt=DateTime.UtcNow;}
    public void Edit(string title, string summary, string description, string category)
    {
        if (State != AppState.Draft) throw new InvalidOperationException("فقط پیش‌نویس قابل ویرایش است.");
        title = title.Trim(); summary = summary.Trim(); category = category.Trim();
        if (title.Length is < 2 or > 100) throw new ArgumentException("عنوان باید بین ۲ تا ۱۰۰ نویسه باشد.");
        if (summary.Length > 160 || description.Length > 10000 || category.Length is < 2 or > 80)
            throw new ArgumentException("طول توضیحات یا دسته‌بندی نامعتبر است.");
        Title = title; Summary = summary; Description = description.Trim(); Category = category; UpdatedAt = DateTime.UtcNow;
    }
}

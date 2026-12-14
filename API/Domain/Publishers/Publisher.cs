namespace Apazone.Domain.Publishers;

public enum PublisherRole { Owner, PublisherAdmin, ReleaseManager, ContentEditor, Analyst, Finance, Support }

public sealed class Publisher
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }
    public byte[] Version { get; private set; } = [];
    private Publisher() { }
    public static Publisher Create(string name)
    {
        name = name.Trim();
        if (name.Length is < 2 or > 120) throw new ArgumentException("نام ناشر باید بین ۲ تا ۱۲۰ نویسه باشد.");
        return new() { Id = Guid.NewGuid(), Name = name, CreatedAt = DateTime.UtcNow };
    }
}

public sealed class Membership
{
    public Guid PublisherId { get; set; }
    public Guid UserId { get; set; }
    public PublisherRole Role { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

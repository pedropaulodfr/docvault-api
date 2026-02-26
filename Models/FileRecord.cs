namespace DocVaultApi.Models;

public class FileRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty; // "document", "image", "video"
    public long FileSize { get; set; }
    public bool IsPrivate { get; set; } = false;
    public string? PrivatePasswordHash { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;
}

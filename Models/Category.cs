namespace DocVaultApi.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; } = false;

    public int? UserId { get; set; }
    public User? User { get; set; }

    public ICollection<FileRecord> Files { get; set; } = new List<FileRecord>();
}

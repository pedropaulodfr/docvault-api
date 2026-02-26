namespace DocVaultApi.DTOs;

public record FileDto(
    int Id,
    string Name,
    string OriginalFileName,
    string MimeType,
    string FileType,
    long FileSize,
    bool IsPrivate,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAt
);

public record UpdateFileRequest(
    string? Name,
    int? CategoryId,
    bool? Deprivatize
);

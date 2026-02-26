namespace DocVaultApi.DTOs;

public record CategoryDto(int Id, string Name, bool IsDefault);
public record CreateCategoryRequest(string Name);

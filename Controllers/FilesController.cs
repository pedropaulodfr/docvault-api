using System.Security.Claims;
using DocVaultApi.Data;
using DocVaultApi.DTOs;
using DocVaultApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocVaultApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FilesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public FilesController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static FileDto ToDto(FileRecord f) => new(
        f.Id, f.Name, f.OriginalFileName, f.MimeType,
        f.FileType, f.FileSize, f.IsPrivate,
        f.CategoryId, f.Category.Name, f.CreatedAt
    );

    [HttpGet]
    public async Task<ActionResult<IEnumerable<FileDto>>> GetAll([FromQuery] int? categoryId)
    {
        var userId = GetUserId();
        var query = _db.Files
            .Include(f => f.Category)
            .Where(f => f.UserId == userId);

        if (categoryId.HasValue)
            query = query.Where(f => f.CategoryId == categoryId.Value);

        var files = await query
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return Ok(files.Select(ToDto));
    }

    [HttpPost("upload")]
    public async Task<ActionResult<FileDto>> Upload(
        [FromForm] IFormFile file,
        [FromForm] string name,
        [FromForm] int categoryId,
        [FromForm] bool isPrivate = false,
        [FromForm] string? privatePassword = null)
    {
        var userId = GetUserId();

        var category = await _db.Categories.FindAsync(categoryId);
        if (category == null) return BadRequest(new { message = "Categoria não encontrada." });

        if (isPrivate && string.IsNullOrWhiteSpace(privatePassword))
            return BadRequest(new { message = "Senha é obrigatória para arquivos privados." });

        // Detect file type
        var mime = file.ContentType;
        var fileType = mime.StartsWith("image/") ? "image"
            : mime.StartsWith("video/") ? "video"
            : "document";

        // Save file to disk
        var uploadsPath = Path.Combine(_env.ContentRootPath, "Uploads", userId.ToString());
        Directory.CreateDirectory(uploadsPath);
        var ext = Path.GetExtension(file.FileName);
        var storedName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(uploadsPath, storedName);

        using (var stream = System.IO.File.Create(fullPath))
            await file.CopyToAsync(stream);

        var record = new FileRecord
        {
            Name = name.Trim(),
            OriginalFileName = file.FileName,
            StoragePath = fullPath,
            MimeType = mime,
            FileType = fileType,
            FileSize = file.Length,
            IsPrivate = isPrivate,
            PrivatePasswordHash = isPrivate
                ? BCrypt.Net.BCrypt.HashPassword(privatePassword)
                : null,
            CategoryId = categoryId,
            UserId = userId
        };

        _db.Files.Add(record);
        await _db.SaveChangesAsync();

        await _db.Entry(record).Reference(r => r.Category).LoadAsync();
        return Ok(ToDto(record));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<FileDto>> GetById(int id)
    {
        var userId = GetUserId();
        var record = await _db.Files
            .Include(f => f.Category)
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (record == null) return NotFound();
        return Ok(ToDto(record));
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(int id, [FromQuery] string? password)
    {
        var userId = GetUserId();
        var record = await _db.Files
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (record == null) return NotFound();

        if (record.IsPrivate)
        {
            if (string.IsNullOrWhiteSpace(password))
                return Unauthorized(new { message = "Este arquivo é privado. Informe a senha." });

            if (!BCrypt.Net.BCrypt.Verify(password, record.PrivatePasswordHash))
                return Unauthorized(new { message = "Senha incorreta." });
        }

        if (!System.IO.File.Exists(record.StoragePath))
            return NotFound(new { message = "Arquivo não encontrado no servidor." });

        var bytes = await System.IO.File.ReadAllBytesAsync(record.StoragePath);
        return File(bytes, record.MimeType, record.OriginalFileName);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<FileDto>> Update(int id, UpdateFileRequest req)
    {
        var userId = GetUserId();
        var record = await _db.Files
            .Include(f => f.Category)
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (record == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.Name))
            record.Name = req.Name.Trim();

        if (req.CategoryId.HasValue)
        {
            var cat = await _db.Categories.FindAsync(req.CategoryId.Value);
            if (cat == null) return BadRequest(new { message = "Categoria inválida." });
            record.CategoryId = req.CategoryId.Value;
            record.Category = cat;
        }

        if (req.Deprivatize == true)
        {
            record.IsPrivate = false;
            record.PrivatePasswordHash = null;
        }

        await _db.SaveChangesAsync();
        return Ok(ToDto(record));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = GetUserId();
        var record = await _db.Files
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (record == null) return NotFound();

        // Delete physical file
        if (System.IO.File.Exists(record.StoragePath))
            System.IO.File.Delete(record.StoragePath);

        _db.Files.Remove(record);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

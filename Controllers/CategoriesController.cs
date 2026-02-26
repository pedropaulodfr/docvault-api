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
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CategoriesController(AppDbContext db)
    {
        _db = db;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetAll()
    {
        var userId = GetUserId();
        var categories = await _db.Categories
            .Where(c => c.IsDefault || c.UserId == userId)
            .OrderBy(c => c.IsDefault ? 0 : 1)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.IsDefault))
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest req)
    {
        var userId = GetUserId();
        var category = new Category
        {
            Name = req.Name.Trim(),
            IsDefault = false,
            UserId = userId
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return Ok(new CategoryDto(category.Id, category.Name, category.IsDefault));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = GetUserId();
        var category = await _db.Categories.FindAsync(id);

        if (category == null) return NotFound();
        if (category.IsDefault) return BadRequest(new { message = "Categorias padrão não podem ser excluídas." });
        if (category.UserId != userId) return Forbid();

        // Move files to "Outros" (id = 6)
        var files = await _db.Files.Where(f => f.CategoryId == id).ToListAsync();
        foreach (var file in files)
            file.CategoryId = 6;

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

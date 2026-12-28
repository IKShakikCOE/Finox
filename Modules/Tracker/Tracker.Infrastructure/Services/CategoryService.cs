using System.Text.RegularExpressions;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Categories;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public CategoryService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct)
    {
        var parents = await _db.Categories.AsNoTracking()
            .Include(c => c.Children.OrderBy(ch => ch.SortOrder))
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        return parents.Select(c => Map(c, includeChildren: true)).ToList();
    }

    public async Task<IReadOnlyList<CategoryDto>> ListFlatAsync(CancellationToken ct)
    {
        var items = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Type)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        return items.Select(c => Map(c, includeChildren: false)).ToList();
    }

    public async Task<IReadOnlyList<CategoryDto>> GetSubcategoriesAsync(Guid parentId, CancellationToken ct)
    {
        var items = await _db.Categories.AsNoTracking()
            .Where(c => c.ParentId == parentId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        return items.Select(c => Map(c, includeChildren: false)).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var item = await _db.Categories.AsNoTracking()
            .Include(c => c.Children.OrderBy(ch => ch.SortOrder))
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException($"No Category with id '{id}' was found.");

        return Map(item, includeChildren: true);
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw ValidationException.ForField("name", "Category name is required.");

        if (request.ParentId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.ParentId.Value, ct))
            throw ValidationException.ForField("parentId", "Parent category was not found.");

        var entity = new Category
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Name = name,
            Code = string.IsNullOrWhiteSpace(request.Code) ? GenerateCode(name) : GenerateCode(request.Code),
            Type = request.Type,
            Icon = request.Icon?.Trim(),
            Color = request.Color?.Trim(),
            ParentId = request.ParentId,
            SortOrder = request.SortOrder,
            IsSystem = false,
            IsFixed = request.IsFixed,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Categories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity, includeChildren: false);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct)
    {
        var existing = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException($"No Category with id '{id}' was found.");

        if (existing.IsSystem)
            throw new ValidationException("System categories cannot be modified.");

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw ValidationException.ForField("name", "Category name is required.");

        if (request.ParentId == id)
            throw ValidationException.ForField("parentId", "A category cannot be its own parent.");

        if (request.ParentId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.ParentId.Value, ct))
            throw ValidationException.ForField("parentId", "Parent category was not found.");

        existing.Name = name;
        existing.Type = request.Type;
        existing.Icon = request.Icon?.Trim();
        existing.Color = request.Color?.Trim();
        existing.ParentId = request.ParentId;
        existing.SortOrder = request.SortOrder;
        existing.IsFixed = request.IsFixed;
        existing.IsActive = request.IsActive;
        existing.IsSystem = false; // prevent privilege escalation
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing, includeChildren: false);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException($"No Category with id '{id}' was found.");

        if (existing.IsSystem)
            throw new ValidationException("System categories cannot be deleted.");

        _db.Categories.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static string GenerateCode(string name)
        => Regex.Replace(name.ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');

    private static CategoryDto Map(Category c, bool includeChildren) => new(
        c.Id, c.Name, c.Code, c.Type, c.Icon, c.Color, c.ParentId,
        c.SortOrder, c.IsSystem, c.IsFixed, c.IsActive,
        includeChildren
            ? c.Children.OrderBy(ch => ch.SortOrder).Select(ch => Map(ch, false)).ToList()
            : []);
}

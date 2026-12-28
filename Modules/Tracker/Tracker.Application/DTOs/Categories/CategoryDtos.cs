using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Categories;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string? Code,
    FlowType Type,
    string? Icon,
    string? Color,
    Guid? ParentId,
    int SortOrder,
    bool IsSystem,
    bool IsFixed,
    bool IsActive,
    IReadOnlyList<CategoryDto> Children);

public sealed class SaveCategoryRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(80)]
    public string? Code { get; set; }

    [Required]
    public FlowType Type { get; set; }

    [MaxLength(80)]
    public string? Icon { get; set; }

    [MaxLength(32)]
    public string? Color { get; set; }

    public Guid? ParentId { get; set; }
    public int SortOrder { get; set; }
    public bool IsFixed { get; set; }
    public bool IsActive { get; set; } = true;
}

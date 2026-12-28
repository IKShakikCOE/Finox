using System.ComponentModel.DataAnnotations;

namespace Identity.Application.DTOs;

public sealed record AuthUserDto(
    Guid Id,
    string Username,
    string Email,
    string FullName);

public sealed record UserProfileDto(
    Guid Id,
    string? FullName,
    string? Email,
    string? Phone,
    string? Avatar,
    string? Designation,
    string? Company,
    string? Address,
    string? City,
    string Country,
    DateOnly? JoinDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class UpdateUserProfileRequest
{
    [MaxLength(150)]
    public string? FullName { get; set; }

    [EmailAddress, MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(40)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Avatar { get; set; }

    [MaxLength(120)]
    public string? Designation { get; set; }

    [MaxLength(150)]
    public string? Company { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }
}

public sealed record UserSettingsDto(
    Guid Id,
    string Currency,
    string Language,
    string DateFormat,
    string Timezone,
    bool EmailNotifications,
    bool PushNotifications,
    bool BudgetAlerts,
    bool WeeklyReport,
    bool ShowProfile,
    bool ShowActivity,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class UpdateUserSettingsRequest
{
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "BDT";

    [MaxLength(10)]
    public string Language { get; set; } = "en";

    [MaxLength(20)]
    public string DateFormat { get; set; } = "YYYY-MM-DD";

    [MaxLength(64)]
    public string Timezone { get; set; } = "Asia/Dhaka";

    public bool EmailNotifications { get; set; } = true;
    public bool PushNotifications { get; set; } = true;
    public bool BudgetAlerts { get; set; } = true;
    public bool WeeklyReport { get; set; } = true;
    public bool ShowProfile { get; set; } = true;
    public bool ShowActivity { get; set; } = true;
}

public sealed class ForgotPasswordDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public sealed class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class RegisterDto
{
    [Required, MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
}

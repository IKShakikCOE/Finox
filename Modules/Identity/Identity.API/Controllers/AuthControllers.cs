using System.ComponentModel.DataAnnotations;
using Finox.Shared.Domain;
using Identity.Domain;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Controllers;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class RegisterApiRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    public RegisterRequest ToDomain() => new()
    {
        Username = Username,
        Email = Email,
        Password = Password,
        FirstName = FirstName,
        LastName = LastName
    };
}

/// <summary>
/// Server-side wrappers around privileged Keycloak operations plus current-user projection.
/// Register and forgot-password are anonymous; change-password and me require a valid token.
/// (Requirement 2.)
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IKeycloakAdminClient _keycloak;
    private readonly ICurrentUser _currentUser;

    public AuthController(IKeycloakAdminClient keycloak, ICurrentUser currentUser)
    {
        _keycloak = keycloak;
        _currentUser = currentUser;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterApiRequest request, CancellationToken ct)
    {
        await _keycloak.CreateUserAsync(request.ToDomain(), ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await _keycloak.SendPasswordResetEmailAsync(request.Email, ct);
        return Ok();
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var valid = await _keycloak.VerifyPasswordAsync(_currentUser.Username, request.CurrentPassword, ct);
        if (!valid)
        {
            throw new Finox.Shared.Domain.ValidationException("The current password is incorrect.");
        }

        await _keycloak.SetPasswordAsync(_currentUser.Id.ToString(), request.NewPassword, ct);
        return Ok();
    }

    [HttpGet("me")]
    public ActionResult<AuthUser> Me()
    {
        var fullName = _currentUser.FullName ?? _currentUser.Username;
        return Ok(new AuthUser
        {
            Id = _currentUser.Id,
            Username = _currentUser.Username,
            Email = _currentUser.Email ?? string.Empty,
            FullName = fullName
        });
    }
}

/// <summary>User profile (partial update) and settings (Requirement 22).</summary>
[ApiController]
[Route("api/user")]
public sealed class UserController : ControllerBase
{
    private readonly IdentityDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public UserController(IdentityDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<UserProfile>> GetProfile(CancellationToken ct)
    {
        var profile = await _db.UserProfiles.FirstOrDefaultAsync(ct);
        if (profile is null)
        {
            profile = new UserProfile
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                Email = _user.Email,
                FullName = _user.FullName ?? _user.Username,
                Country = "Bangladesh",
                JoinDate = DateOnly.FromDateTime(DateTime.UtcNow),
                CreatedAt = DateTime.UtcNow
            };
            _db.UserProfiles.Add(profile);
            await _db.SaveChangesAsync(ct);
        }
        return Ok(profile);
    }

    [HttpPut("profile")]
    public async Task<ActionResult<UserProfile>> UpdateProfile([FromBody] UserProfile input, CancellationToken ct)
    {
        var existing = await _db.UserProfiles.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            var created = new UserProfile
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                FullName = input.FullName,
                Email = string.IsNullOrWhiteSpace(input.Email) ? _user.Email : input.Email.Trim(),
                Phone = input.Phone,
                Avatar = input.Avatar,
                Designation = input.Designation,
                Company = input.Company,
                Address = input.Address,
                City = input.City,
                Country = string.IsNullOrWhiteSpace(input.Country) ? "Bangladesh" : input.Country.Trim(),
                JoinDate = DateOnly.FromDateTime(DateTime.UtcNow),
                CreatedAt = DateTime.UtcNow
            };
            _db.UserProfiles.Add(created);
            await _db.SaveChangesAsync(ct);
            return Ok(created);
        }

        if (input.FullName is not null) existing.FullName = input.FullName;
        if (input.Email is not null) existing.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        if (input.Phone is not null) existing.Phone = input.Phone;
        if (input.Avatar is not null) existing.Avatar = input.Avatar;
        if (input.Designation is not null) existing.Designation = input.Designation;
        if (input.Company is not null) existing.Company = input.Company;
        if (input.Address is not null) existing.Address = input.Address;
        if (input.City is not null) existing.City = input.City;
        if (!string.IsNullOrWhiteSpace(input.Country)) existing.Country = input.Country.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(existing);
    }

    [HttpGet("settings")]
    public async Task<ActionResult<UserSettings>> GetSettings(CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new UserSettings
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                CreatedAt = DateTime.UtcNow
            };
            _db.UserSettings.Add(settings);
            await _db.SaveChangesAsync(ct);
        }
        return Ok(settings);
    }

    [HttpPut("settings")]
    public async Task<ActionResult<UserSettings>> UpdateSettings([FromBody] UserSettings input, CancellationToken ct)
    {
        var currency = string.IsNullOrWhiteSpace(input.Currency) ? "BDT" : input.Currency.Trim().ToUpperInvariant();
        if (currency.Length != 3)
            throw new Finox.Shared.Domain.ValidationException("Currency must be a 3-letter ISO-4217 code.");

        var language = input.Language?.Trim().ToLowerInvariant() == "bn" ? "bn" : "en";
        var dateFormat = input.DateFormat?.Trim() switch
        {
            "DD-MM-YYYY" => "DD-MM-YYYY",
            "DD/MM/YYYY" => "DD/MM/YYYY",
            "MM/DD/YYYY" => "MM/DD/YYYY",
            _ => "YYYY-MM-DD"
        };
        var timezone = string.IsNullOrWhiteSpace(input.Timezone) ? "Asia/Dhaka" : input.Timezone.Trim();

        var existing = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            var created = new UserSettings
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                Currency = currency,
                Language = language,
                DateFormat = dateFormat,
                Timezone = timezone,
                EmailNotifications = input.EmailNotifications,
                PushNotifications = input.PushNotifications,
                BudgetAlerts = input.BudgetAlerts,
                WeeklyReport = input.WeeklyReport,
                ShowProfile = input.ShowProfile,
                ShowActivity = input.ShowActivity,
                CreatedAt = DateTime.UtcNow
            };
            _db.UserSettings.Add(created);
            await _db.SaveChangesAsync(ct);
            return Ok(created);
        }

        existing.Currency = currency;
        existing.Language = language;
        existing.DateFormat = dateFormat;
        existing.Timezone = timezone;
        existing.EmailNotifications = input.EmailNotifications;
        existing.PushNotifications = input.PushNotifications;
        existing.BudgetAlerts = input.BudgetAlerts;
        existing.WeeklyReport = input.WeeklyReport;
        existing.ShowProfile = input.ShowProfile;
        existing.ShowActivity = input.ShowActivity;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(existing);
    }
}


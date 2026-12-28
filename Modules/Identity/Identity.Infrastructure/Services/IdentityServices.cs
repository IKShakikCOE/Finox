using Finox.Shared.Domain;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly IKeycloakAdminClient _keycloak;
    private readonly ICurrentUser _currentUser;

    public AuthService(IKeycloakAdminClient keycloak, ICurrentUser currentUser)
    {
        _keycloak = keycloak;
        _currentUser = currentUser;
    }

    public Task RegisterAsync(RegisterDto request, CancellationToken ct)
        => _keycloak.CreateUserAsync(new RegisterRequest
        {
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            Password = request.Password,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim()
        }, ct);

    public Task ForgotPasswordAsync(ForgotPasswordDto request, CancellationToken ct)
        => _keycloak.SendPasswordResetEmailAsync(request.Email.Trim(), ct);

    public async Task ChangePasswordAsync(ChangePasswordDto request, CancellationToken ct)
    {
        var valid = await _keycloak.VerifyPasswordAsync(_currentUser.Username, request.CurrentPassword, ct);
        if (!valid)
            throw new ValidationException("The current password is incorrect.");

        await _keycloak.SetPasswordAsync(_currentUser.Id.ToString(), request.NewPassword, ct);
    }

    public AuthUserDto GetCurrentUser() => new(
        _currentUser.Id,
        _currentUser.Username,
        _currentUser.Email ?? string.Empty,
        _currentUser.FullName ?? _currentUser.Username);
}

public sealed class UserService : IUserService
{
    private readonly IdentityDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public UserService(IdentityDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    public async Task<UserProfileDto> GetProfileAsync(CancellationToken ct)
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

        return MapProfile(profile);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(UpdateUserProfileRequest request, CancellationToken ct)
    {
        var existing = await _db.UserProfiles.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            var created = new UserProfile
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                FullName = request.FullName?.Trim(),
                Email = string.IsNullOrWhiteSpace(request.Email) ? _user.Email : request.Email.Trim(),
                Phone = request.Phone?.Trim(),
                Avatar = request.Avatar?.Trim(),
                Designation = request.Designation?.Trim(),
                Company = request.Company?.Trim(),
                Address = request.Address?.Trim(),
                City = request.City?.Trim(),
                Country = string.IsNullOrWhiteSpace(request.Country) ? "Bangladesh" : request.Country.Trim(),
                JoinDate = DateOnly.FromDateTime(DateTime.UtcNow),
                CreatedAt = DateTime.UtcNow
            };
            _db.UserProfiles.Add(created);
            await _db.SaveChangesAsync(ct);
            return MapProfile(created);
        }

        if (request.FullName is not null) existing.FullName = request.FullName.Trim();
        if (request.Email is not null) existing.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        if (request.Phone is not null) existing.Phone = request.Phone.Trim();
        if (request.Avatar is not null) existing.Avatar = request.Avatar.Trim();
        if (request.Designation is not null) existing.Designation = request.Designation.Trim();
        if (request.Company is not null) existing.Company = request.Company.Trim();
        if (request.Address is not null) existing.Address = request.Address.Trim();
        if (request.City is not null) existing.City = request.City.Trim();
        if (!string.IsNullOrWhiteSpace(request.Country)) existing.Country = request.Country.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return MapProfile(existing);
    }

    public async Task<UserSettingsDto> GetSettingsAsync(CancellationToken ct)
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

        return MapSettings(settings);
    }

    public async Task<UserSettingsDto> UpdateSettingsAsync(UpdateUserSettingsRequest request, CancellationToken ct)
    {
        var currency = MoneyHelper.NormalizeCurrency(request.Currency);
        var language = request.Language?.Trim().ToLowerInvariant() == "bn" ? "bn" : "en";
        var dateFormat = request.DateFormat?.Trim() switch
        {
            "DD-MM-YYYY" => "DD-MM-YYYY",
            "DD/MM/YYYY" => "DD/MM/YYYY",
            "MM/DD/YYYY" => "MM/DD/YYYY",
            _ => "YYYY-MM-DD"
        };
        var timezone = string.IsNullOrWhiteSpace(request.Timezone) ? "Asia/Dhaka" : request.Timezone.Trim();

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
                EmailNotifications = request.EmailNotifications,
                PushNotifications = request.PushNotifications,
                BudgetAlerts = request.BudgetAlerts,
                WeeklyReport = request.WeeklyReport,
                ShowProfile = request.ShowProfile,
                ShowActivity = request.ShowActivity,
                CreatedAt = DateTime.UtcNow
            };
            _db.UserSettings.Add(created);
            await _db.SaveChangesAsync(ct);
            return MapSettings(created);
        }

        existing.Currency = currency;
        existing.Language = language;
        existing.DateFormat = dateFormat;
        existing.Timezone = timezone;
        existing.EmailNotifications = request.EmailNotifications;
        existing.PushNotifications = request.PushNotifications;
        existing.BudgetAlerts = request.BudgetAlerts;
        existing.WeeklyReport = request.WeeklyReport;
        existing.ShowProfile = request.ShowProfile;
        existing.ShowActivity = request.ShowActivity;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return MapSettings(existing);
    }

    private static UserProfileDto MapProfile(UserProfile p) => new(
        p.Id, p.FullName, p.Email, p.Phone, p.Avatar, p.Designation, p.Company,
        p.Address, p.City, p.Country, p.JoinDate, p.CreatedAt, p.UpdatedAt);

    private static UserSettingsDto MapSettings(UserSettings s) => new(
        s.Id, s.Currency, s.Language, s.DateFormat, s.Timezone,
        s.EmailNotifications, s.PushNotifications, s.BudgetAlerts,
        s.WeeklyReport, s.ShowProfile, s.ShowActivity, s.CreatedAt, s.UpdatedAt);
}

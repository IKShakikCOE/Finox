using Identity.Application.DTOs;

namespace Identity.Application.Interfaces;

public interface IAuthService
{
    Task RegisterAsync(RegisterDto request, CancellationToken ct);
    Task ForgotPasswordAsync(ForgotPasswordDto request, CancellationToken ct);
    Task ChangePasswordAsync(ChangePasswordDto request, CancellationToken ct);
    AuthUserDto GetCurrentUser();
}

public interface IUserService
{
    Task<UserProfileDto> GetProfileAsync(CancellationToken ct);
    Task<UserProfileDto> UpdateProfileAsync(UpdateUserProfileRequest request, CancellationToken ct);
    Task<UserSettingsDto> GetSettingsAsync(CancellationToken ct);
    Task<UserSettingsDto> UpdateSettingsAsync(UpdateUserSettingsRequest request, CancellationToken ct);
}

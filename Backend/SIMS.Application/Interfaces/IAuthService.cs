using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
    Task<UserAccountDto> CreateUserAccountAsync(CreateUserAccountDto request);
    Task<UserProfileDto?> GetUserProfileAsync(string username);
    Task<IEnumerable<UserAccountDto>> GetAllUserAccountsAsync();
    Task<bool> ToggleUserStatusAsync(int userId);
    Task<bool> DeleteUserAccountAsync(int userId);
    Task<bool> ChangePasswordAsync(string username, ChangePasswordDto request);
    Task EnsureSeedDataAsync();
}

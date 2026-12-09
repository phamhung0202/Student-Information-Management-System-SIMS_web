using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;
using Xunit;

namespace SIMS.Tests.UnitTests;

public class AuthServiceTests
{
    private readonly Mock<IUserAccountRepository> _mockUserRepo;
    private readonly Mock<IStudentRepository> _mockStudentRepo;
    private readonly Mock<ILecturerRepository> _mockLecturerRepo;
    private readonly PasswordHasherService _passwordHasher;
    private readonly Mock<IJwtTokenService> _mockJwtService;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _mockUserRepo = new Mock<IUserAccountRepository>();
        _mockStudentRepo = new Mock<IStudentRepository>();
        _mockLecturerRepo = new Mock<ILecturerRepository>();
        _passwordHasher = new PasswordHasherService();
        _mockJwtService = new Mock<IJwtTokenService>();

        _authService = new AuthService(
            _mockUserRepo.Object,
            _mockStudentRepo.Object,
            _mockLecturerRepo.Object,
            _passwordHasher,
            _mockJwtService.Object
        );
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        var user = new UserAccount { Username = "testuser" };
        var password = "SecurePassword123!";

        var hash = _passwordHasher.HashPassword(user, password);

        Assert.NotEmpty(hash);
        Assert.True(_passwordHasher.VerifyPassword(user, hash, password));
        Assert.False(_passwordHasher.VerifyPassword(user, hash, "WrongPassword"));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var user = new UserAccount
        {
            UserId = 1,
            PersonId = 1,
            Username = "admin",
            Role = "Admin",
            IsActive = true,
            Person = new Admin { FullName = "System Admin", Email = "admin@uni.edu" }
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Password123!");

        _mockUserRepo.Setup(r => r.GetByUsernameAsync("admin")).ReturnsAsync(user);
        _mockJwtService.Setup(j => j.GenerateToken(user)).Returns(("fake-jwt-token", DateTime.UtcNow.AddHours(24)));

        var request = new LoginRequestDto { Username = "admin", Password = "Password123!" };

        // Act
        var response = await _authService.LoginAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("fake-jwt-token", response.Token);
        Assert.Equal("admin", response.Username);
        Assert.Equal("Admin", response.Role);
    }

    [Fact]
    public async Task LoginAsync_InactiveUser_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var user = new UserAccount
        {
            UserId = 2,
            Username = "lockeduser",
            Role = "Student",
            IsActive = false
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Password123!");

        _mockUserRepo.Setup(r => r.GetByUsernameAsync("lockeduser")).ReturnsAsync(user);

        var request = new LoginRequestDto { Username = "lockeduser", Password = "Password123!" };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.LoginAsync(request));
        Assert.Contains("locked or disabled", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var user = new UserAccount
        {
            UserId = 1,
            Username = "admin",
            Role = "Admin",
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "CorrectPassword!");

        _mockUserRepo.Setup(r => r.GetByUsernameAsync("admin")).ReturnsAsync(user);

        var request = new LoginRequestDto { Username = "admin", Password = "WrongPassword" };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _authService.LoginAsync(request));
        Assert.Contains("incorrect", ex.Message);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Lecturer")]
    [InlineData("Student")]
    public async Task ChangePasswordAsync_AllRoles_SuccessWhenValid(string role)
    {
        // Arrange
        var username = $"user_{role.ToLower()}";
        var user = new UserAccount
        {
            UserId = 10,
            Username = username,
            Role = role,
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "OldPassword123!");

        _mockUserRepo.Setup(r => r.GetByUsernameAsync(username)).ReturnsAsync(user);
        _mockUserRepo.Setup(r => r.UpdateAsync(It.IsAny<UserAccount>())).Returns(Task.CompletedTask);

        var request = new ChangePasswordDto
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewValidPassword2026@",
            ConfirmNewPassword = "NewValidPassword2026@"
        };

        // Act
        var result = await _authService.ChangePasswordAsync(username, request);

        // Assert
        Assert.True(result);
        _mockUserRepo.Verify(r => r.UpdateAsync(It.Is<UserAccount>(u => _passwordHasher.VerifyPassword(u, u.PasswordHash, "NewValidPassword2026@"))), Times.Once);
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsArgumentException()
    {
        // Arrange
        var user = new UserAccount
        {
            UserId = 1,
            Username = "student1",
            Role = "Student",
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "ActualPassword123!");

        _mockUserRepo.Setup(r => r.GetByUsernameAsync("student1")).ReturnsAsync(user);

        var request = new ChangePasswordDto
        {
            CurrentPassword = "IncorrectCurrentPassword!",
            NewPassword = "NewPassword123@",
            ConfirmNewPassword = "NewPassword123@"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _authService.ChangePasswordAsync("student1", request));
        Assert.Contains("The current password is incorrect", ex.Message);
    }

    [Fact]
    public async Task ChangePasswordAsync_MismatchedConfirmPassword_ThrowsArgumentException()
    {
        // Arrange
        var request = new ChangePasswordDto
        {
            CurrentPassword = "CurrentPassword123!",
            NewPassword = "NewPassword123@",
            ConfirmNewPassword = "DifferentPassword123@"
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _authService.ChangePasswordAsync("user", request));
        Assert.Contains("does not match", ex.Message);
    }

    [Theory]
    [InlineData("short1!")] // < 8 characters
    [InlineData("alllowercase123!")] // No uppercase
    [InlineData("NoNumberPassword!")] // No number
    [InlineData("NoSpecialChar123")] // No special character
    [InlineData("MậtKhẩuCóDấu123@")] // Vietnamese diacritics
    public async Task ChangePasswordAsync_WeakOrInvalidPassword_ThrowsArgumentException(string weakPassword)
    {
        // Arrange
        var request = new ChangePasswordDto
        {
            CurrentPassword = "ValidCurrentPassword123!",
            NewPassword = weakPassword,
            ConfirmNewPassword = weakPassword
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _authService.ChangePasswordAsync("admin", request));
    }
}

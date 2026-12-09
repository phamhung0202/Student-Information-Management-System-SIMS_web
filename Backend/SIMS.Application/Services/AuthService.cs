using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Core.Constants;
using SIMS.Core.Entities;
using SIMS.Core.Interfaces;

namespace SIMS.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserAccountRepository _userRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ILecturerRepository _lecturerRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUserAccountRepository userRepository,
        IStudentRepository studentRepository,
        ILecturerRepository lecturerRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _studentRepository = studentRepository;
        _lecturerRepository = lecturerRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("Username and password are required.");

        var user = await _userRepository.GetByUsernameAsync(request.Username.Trim());

        if (user == null)
            throw new UnauthorizedAccessException("The username or password is incorrect.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Your account has been locked or disabled.");

        var passwordMatches = _passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password);
        if (!passwordMatches)
            throw new UnauthorizedAccessException("The username or password is incorrect.");

        var (token, expiresAt) = _jwtTokenService.GenerateToken(user);

        return new AuthResponseDto
        {
            Token = token,
            Username = user.Username,
            FullName = user.Person?.FullName ?? user.Username,
            Role = user.Role,
            UserId = user.UserId,
            PersonId = user.PersonId,
            ExpiresAt = expiresAt
        };
    }

    public async Task<UserAccountDto> CreateUserAccountAsync(CreateUserAccountDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("Username and password are required.");

        if (await _userRepository.UsernameExistsAsync(request.Username))
            throw new InvalidOperationException($"Username '{request.Username}' already exists.");

        var user = new UserAccount
        {
            PersonId = request.PersonId,
            Username = request.Username.Trim().ToLower(),
            Role = request.Role,
            IsActive = true
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await _userRepository.AddAsync(user);

        var created = await _userRepository.GetByIdAsync(user.UserId);

        return new UserAccountDto
        {
            UserId = user.UserId,
            PersonId = user.PersonId,
            FullName = created?.Person?.FullName ?? string.Empty,
            Username = user.Username,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }

    public async Task<UserProfileDto?> GetUserProfileAsync(string username)
    {
        var user = await _userRepository.GetByUsernameAsync(username);
        if (user == null) return null;

        var profile = new UserProfileDto
        {
            Username = user.Username,
            FullName = user.Person?.FullName ?? user.Username,
            Email = user.Person?.Email ?? string.Empty,
            Role = user.Role
        };

        if (user.Person is Student student)
        {
            profile.StudentNumber = student.StudentNumber;
            profile.AcademicProgram = student.AcademicProgram;
        }
        else if (user.Person is Lecturer lecturer)
        {
            profile.StaffNumber = lecturer.StaffNumber;
            profile.Department = lecturer.Department;
        }
        else if (user.Person is Admin admin)
        {
            profile.AdminStaffNumber = admin.StaffNumber;
        }

        return profile;
    }

    public async Task<IEnumerable<UserAccountDto>> GetAllUserAccountsAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(u =>
        {
            var userCode = string.Empty;
            if (u.Person is Student s)
            {
                userCode = s.StudentNumber;
            }
            else if (u.Person is Lecturer l)
            {
                userCode = l.StaffNumber;
            }
            else if (u.Person is Admin a)
            {
                userCode = a.StaffNumber;
            }

            return new UserAccountDto
            {
                UserId = u.UserId,
                PersonId = u.PersonId,
                FullName = u.Person?.FullName ?? string.Empty,
                Username = u.Username,
                Role = u.Role,
                UserCode = userCode,
                IsActive = u.IsActive
            };
        });
    }

    public async Task<bool> ToggleUserStatusAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return false;

        user.IsActive = !user.IsActive;
        await _userRepository.UpdateAsync(user);
        return true;
    }

    public async Task<bool> DeleteUserAccountAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return false;

        if (user.Person is Student student)
        {
            await _studentRepository.DeleteAsync(student);
            return true;
        }

        if (user.Person is Lecturer lecturer)
        {
            await _lecturerRepository.DeleteAsync(lecturer);
            return true;
        }

        if (user.PersonId > 0 && user.Person == null)
        {
            if (string.Equals(user.Role, "Student", StringComparison.OrdinalIgnoreCase))
            {
                var studentProfile = await _studentRepository.GetByIdAsync(user.PersonId);
                if (studentProfile != null)
                {
                    await _studentRepository.DeleteAsync(studentProfile);
                    return true;
                }
            }
            else if (string.Equals(user.Role, "Lecturer", StringComparison.OrdinalIgnoreCase))
            {
                var lecturerProfile = await _lecturerRepository.GetByIdAsync(user.PersonId);
                if (lecturerProfile != null)
                {
                    await _lecturerRepository.DeleteAsync(lecturerProfile);
                    return true;
                }
            }
        }

        await _userRepository.DeleteAsync(user);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(string username, ChangePasswordDto request)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Invalid username.");

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            throw new ArgumentException("Please enter your current password.");

        if (string.IsNullOrWhiteSpace(request.NewPassword))
            throw new ArgumentException("Please enter a new password.");

        if (request.NewPassword != request.ConfirmNewPassword)
            throw new ArgumentException("The confirmation password does not match the new password.");

        // Password policy:
        // - At least 8 characters
        // - At least 1 uppercase letter (A-Z)
        // - At least 1 digit (0-9)
        // - At least 1 special character (!@#$%^&*...)
        // - Remaining characters unaccented lowercase (a-z)
        if (request.NewPassword.Length < 8)
            throw new ArgumentException("The new password must be at least 8 characters long.");

        if (!System.Text.RegularExpressions.Regex.IsMatch(request.NewPassword, @"[A-Z]"))
            throw new ArgumentException("The new password must contain at least one uppercase letter (A-Z).");

        if (!System.Text.RegularExpressions.Regex.IsMatch(request.NewPassword, @"[0-9]"))
            throw new ArgumentException("The new password must contain at least one digit (0-9).");

        if (!System.Text.RegularExpressions.Regex.IsMatch(request.NewPassword, @"[^a-zA-Z0-9]"))
            throw new ArgumentException("The new password must contain at least one special character (!@#$%^&*...).");

        // Ensure allowed character set (unaccented uppercase, unaccented lowercase, digits, special characters)
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.NewPassword, @"^[a-zA-Z0-9!@#$%^&*()_+\-=\[\]{};':"",.<>/?\\|`~]+$"))
            throw new ArgumentException("The new password may contain only unaccented letters, digits, and special characters.");

        var user = await _userRepository.GetByUsernameAsync(username)
            ?? throw new KeyNotFoundException("User account not found.");

        // Verify current password
        var isCurrentValid = _passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword);
        if (!isCurrentValid)
            throw new ArgumentException("The current password is incorrect.");

        // Hash and save new password
        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _userRepository.UpdateAsync(user);

        return true;
    }

    public async Task EnsureSeedDataAsync()
    {
        // Check if admin user exists
        var adminUser = await _userRepository.GetByUsernameAsync("admin");
        if (adminUser == null)
        {
            var adminPerson = new Admin
            {
                FullName = "System Administrator",
                Email = "admin@university.edu.vn",
                StaffNumber = "ADM001"
            };

            var newAdminUser = new UserAccount
            {
                Person = adminPerson,
                Username = "admin",
                Role = "Admin",
                IsActive = true
            };
            newAdminUser.PasswordHash = _passwordHasher.HashPassword(newAdminUser, "Admin@123");

            await _userRepository.AddAsync(newAdminUser);
        }

        // Check if a demo lecturer exists
        var lecturerUser = await _userRepository.GetByUsernameAsync("lecturer");
        if (lecturerUser == null)
        {
            var lecturerPerson = new Lecturer
            {
                FullName = "TS. Tran Van B",
                Email = "tranvanb@university.edu.vn",
                StaffNumber = "GV001",
                Department = "Department of Information Technology"
            };

            var newLecturerUser = new UserAccount
            {
                Person = lecturerPerson,
                Username = "lecturer",
                Role = "Lecturer",
                IsActive = true
            };
            newLecturerUser.PasswordHash = _passwordHasher.HashPassword(newLecturerUser, "Lecturer@123");

            await _userRepository.AddAsync(newLecturerUser);
        }

        // Check if a demo student exists
        var studentUser = await _userRepository.GetByUsernameAsync("student");
        if (studentUser == null)
        {
            var studentPerson = new Student
            {
                FullName = "Nguyen Thi Mai",
                Email = "nguyenthimai@university.edu.vn",
                StudentNumber = "SV2026001",
                AcademicProgram = StandardMajors.SoftwareEngineering
            };

            var newStudentUser = new UserAccount
            {
                Person = studentPerson,
                Username = "student",
                Role = "Student",
                IsActive = true
            };
            newStudentUser.PasswordHash = _passwordHasher.HashPassword(newStudentUser, "Student@123");

            await _userRepository.AddAsync(newStudentUser);
        }

        var orphanedStudents = await _studentRepository.GetWithoutUserAccountAsync();
        foreach (var orphanedStudent in orphanedStudents)
        {
            await _studentRepository.DeleteAsync(orphanedStudent);
        }

        var orphanedLecturers = await _lecturerRepository.GetWithoutUserAccountAsync();
        foreach (var orphanedLecturer in orphanedLecturers)
        {
            await _lecturerRepository.DeleteAsync(orphanedLecturer);
        }
    }
}

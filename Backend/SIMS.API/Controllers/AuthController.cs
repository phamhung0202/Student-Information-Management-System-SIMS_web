using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        var response = await _authService.LoginAsync(request);
        return Ok(response);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> GetCurrentUser()
    {
        var username = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username))
            return Unauthorized(new { message = "Unable to identify the user from the current session." });

        var profile = await _authService.GetUserProfileAsync(username);
        if (profile == null)
            return NotFound(new { message = "User account was not found." });

        return Ok(profile);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
    {
        var username = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username))
            return Unauthorized(new { message = "Unable to identify the user from the current session." });

        try
        {
            await _authService.ChangePasswordAsync(username, request);
            return Ok(new { message = "Password changed successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserAccountDto>>> GetAllUsers()
    {
        var users = await _authService.GetAllUserAccountsAsync();
        return Ok(users);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("users")]
    public async Task<ActionResult<UserAccountDto>> CreateUserAccount([FromBody] CreateUserAccountDto request)
    {
        var user = await _authService.CreateUserAccountAsync(request);
        return CreatedAtAction(nameof(GetAllUsers), new { id = user.UserId }, user);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("users/{id}/toggle-status")]
    public async Task<IActionResult> ToggleUserStatus(int id)
    {
        var success = await _authService.ToggleUserStatusAsync(id);
        if (!success)
            return NotFound(new { message = $"User account with ID {id} was not found." });

        return Ok(new { message = "Account status updated successfully." });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var success = await _authService.DeleteUserAccountAsync(id);
        if (!success)
            return NotFound(new { message = $"User account with ID {id} was not found." });

        return Ok(new { message = "User account deleted successfully." });
    }
}

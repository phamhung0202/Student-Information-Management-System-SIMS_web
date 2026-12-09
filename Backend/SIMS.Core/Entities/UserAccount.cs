namespace SIMS.Core.Entities;

public class UserAccount
{
    public int UserId { get; set; }
    public int PersonId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // "Admin", "Lecturer", "Student"
    public bool IsActive { get; set; } = true;

    // Navigation property
    public virtual Person Person { get; set; } = null!;
}

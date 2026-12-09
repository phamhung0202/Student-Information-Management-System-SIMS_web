namespace SIMS.Core.Entities;

public abstract class Person
{
    public int PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    // Navigation property: One Person can have zero or one UserAccount
    public virtual UserAccount? UserAccount { get; set; }
}

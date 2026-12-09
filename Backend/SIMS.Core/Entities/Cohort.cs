namespace SIMS.Core.Entities;

public class Cohort
{
    public int CohortId { get; set; }
    public string CohortCode { get; set; } = string.Empty; // "01", "02", "03"
    public string CohortName { get; set; } = string.Empty; // e.g. "Cohort 01", "Cohort 02"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

namespace SIMS.Core.Entities;

public class ClassStudent
{
    public int ClassStudentId { get; set; }
    public int ClassId { get; set; }
    public int StudentId { get; set; }
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;

    public virtual ClassEntity Class { get; set; } = null!;
    public virtual Student Student { get; set; } = null!;
}

namespace SIMS.Core.Entities;

public class Room
{
    public int Id { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public virtual ICollection<ScheduleSession> Sessions { get; set; } = new List<ScheduleSession>();
}

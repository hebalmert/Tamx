namespace Tamx.Domain.EntitiesSchedule;

public class ScheduleEventDTO
{
    public Guid Id { get; set; }
    public Guid SourceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool IsAllDay { get; set; } = true;
    public string Status { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string TextColor { get; set; } = "#FFFFFF";
}

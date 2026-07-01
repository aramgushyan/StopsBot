namespace Domain.Entities;

public class RequestLog
{
    public long Id { get; set; }
    public DateTime LoggedAt { get; set; }
    public long UserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? EventData { get; set; }
}

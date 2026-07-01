namespace Domain.Entities;

public class DailyMetric
{
    public DateOnly Date { get; set; }
    public long RequestCount { get; set; }
    public int UniqueUserCount { get; set; }
}

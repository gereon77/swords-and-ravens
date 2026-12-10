namespace agot_bg_website.Domain;

public class UserUsageMetric
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public DateTimeOffset Minute { get; set; }
    public long Requests { get; set; }
    public long PlayRequests { get; set; }
}

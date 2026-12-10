using agot_bg_website.Data;
using agot_bg_website.Domain;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace agot_bg_website.Areas.Admin.Pages.Usage;

public class IndexModel(ApplicationDbContext db, IConfiguration configuration) : PageModel
{
    public sealed record UserUsage(Guid Id, string? UserName, long Requests, long PlayRequests);

    public bool Enabled => configuration.GetValue("UsageMetrics:Enabled", true);
    public IReadOnlyList<UsageMetric> Metrics { get; private set; } = [];
    public IReadOnlyList<UserUsage> ActiveUsers { get; private set; } = [];
    public DateTimeOffset AccountUsageSince { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddDays(-7);
        Metrics = await db
            .UsageMetrics.AsNoTracking()
            .Where(m => m.Hour >= cutoff)
            .OrderByDescending(m => m.Hour)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var currentMinute = new DateTimeOffset(
            now.Year,
            now.Month,
            now.Day,
            now.Hour,
            now.Minute,
            0,
            TimeSpan.Zero
        );
        AccountUsageSince = currentMinute.AddHours(-24);
        ActiveUsers = await AccountUsageQuery(db, AccountUsageSince, currentMinute)
            .ToListAsync(cancellationToken);
    }

    internal static IQueryable<UserUsage> AccountUsageQuery(
        ApplicationDbContext db,
        DateTimeOffset since,
        DateTimeOffset currentMinute
    ) =>
        db
            .UserUsageMetrics.AsNoTracking()
            .Where(m => !m.User.IsDeleted && m.Minute >= since && m.Minute <= currentMinute)
            .GroupBy(m => new { m.UserId, m.User.UserName })
            .Select(g => new
            {
                Id = g.Key.UserId,
                g.Key.UserName,
                Requests = g.Sum(m => m.Requests),
                PlayRequests = g.Sum(m => m.PlayRequests),
            })
            .OrderByDescending(u => u.PlayRequests)
            .ThenByDescending(u => u.Requests)
            .ThenBy(u => u.Id)
            .Take(50)
            .Select(u => new UserUsage(u.Id, u.UserName, u.Requests, u.PlayRequests));
}

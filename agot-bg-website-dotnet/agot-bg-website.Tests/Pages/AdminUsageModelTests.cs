using agot_bg_website.Areas.Admin.Pages.Usage;
using agot_bg_website.Data;
using agot_bg_website.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace agot_bg_website.Tests.Pages;

public class AdminUsageModelTests
{
    [Fact]
    public void AccountUsageQueryTranslatesToPostgres()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=unused;Database=unused;Username=unused;Password=unused")
            .Options;
        using var db = new ApplicationDbContext(options);
        var now = DateTimeOffset.UtcNow;
        var sql = IndexModel.AccountUsageQuery(db, now.AddHours(-24), now).ToQueryString();
        Assert.Contains("GROUP BY", sql);
        Assert.Contains("LIMIT", sql);
    }

    [Fact]
    public async Task ListsLast24HoursByGameEntriesThenRequests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new ApplicationDbContext(options);
        var now = DateTimeOffset.UtcNow;
        var minute = new DateTimeOffset(
            now.Year,
            now.Month,
            now.Day,
            now.Hour,
            now.Minute,
            0,
            TimeSpan.Zero
        );
        var active = new ApplicationUser { UserName = "active" };
        var plays = new ApplicationUser { UserName = "plays" };
        var old = new ApplicationUser { UserName = "old" };
        var deleted = new ApplicationUser { UserName = "deleted", IsDeleted = true };
        db.Users.AddRange(active, plays, old, deleted);
        db.UserUsageMetrics.AddRange(
            new UserUsageMetric
            {
                User = active,
                Minute = minute,
                Requests = 100,
                PlayRequests = 1,
            },
            new UserUsageMetric
            {
                User = plays,
                Minute = minute.AddHours(-23),
                Requests = 5,
                PlayRequests = 3,
            },
            new UserUsageMetric
            {
                User = plays,
                Minute = minute,
                Requests = 4,
                PlayRequests = 2,
            },
            new UserUsageMetric
            {
                User = old,
                Minute = minute.AddHours(-25),
                Requests = 200,
                PlayRequests = 200,
            },
            new UserUsageMetric
            {
                User = deleted,
                Minute = minute,
                Requests = 200,
                PlayRequests = 200,
            }
        );
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var model = new IndexModel(db, new ConfigurationBuilder().Build());
        await model.OnGetAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["plays", "active"], model.ActiveUsers.Select(u => u.UserName));
        Assert.Equal(9, model.ActiveUsers[0].Requests);
        Assert.Equal(5, model.ActiveUsers[0].PlayRequests);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReportingDashboard.Data;

namespace ReportingDashboard.Tests;

// NFR8: a new report appears once its record and permissions are added to the database,
// with no changes to the Reports page. This class has its own test database, so the
// extra report does not affect the other tests.
public class NewReportTests(TestApp app) : IClassFixture<TestApp>
{
    private async Task AddInventoryReportForEmployeesAsync()
    {
        var dbFactory = app.Services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        using var db = await dbFactory.CreateDbContextAsync();
        if (await db.Reports.AnyAsync(r => r.ReportId == 4))
        {
            return;
        }

        db.Reports.Add(new Report
        {
            ReportId = 4,
            Title = "Inventory Levels",
            Description = "Stock on hand by warehouse.",
            Category = "Operations"
        });
        db.ReportPermissions.Add(new ReportPermission { RoleId = 1, ReportId = 4 });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task NewReport_IsListedForPermittedRole()
    {
        await AddInventoryReportForEmployeesAsync();

        var response = await app.GetAsync("/reports", userId: 1);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Inventory Levels", html);
        Assert.Contains("Stock on hand by warehouse.", html);
    }

    [Fact]
    public async Task NewReport_IsHiddenFromRoleWithoutPermission()
    {
        await AddInventoryReportForEmployeesAsync();

        // Taylor Brooks is a Manager, and only Employees were given this report.
        var response = await app.GetAsync("/reports", userId: 3);
        var html = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("Inventory Levels", html);
    }
}

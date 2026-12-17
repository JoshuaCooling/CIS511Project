using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReportingDashboard.Data;
using ReportingDashboard.Reports;

namespace ReportingDashboard.Tests;

// Checks the tables used for PDF export against totals worked out from the sample data.
public class ReportTotalsTests(TestApp app) : IClassFixture<TestApp>
{
    private async Task<ReportTable> BuildTableAsync(IReportExport export)
    {
        var dbFactory = app.Services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        using var db = await dbFactory.CreateDbContextAsync();
        return await export.BuildTableAsync(db);
    }

    private static string Dollars(decimal amount) => amount.ToString("C0");

    [Fact]
    public async Task RegionalSales_JanuaryTotalAddsUpAllRegions()
    {
        var table = await BuildTableAsync(new RegionalSalesExport());

        // 20,000 + 25,000 + 30,000 + 35,000
        Assert.Equal(Dollars(110000), table.Rows[0].Last());
    }

    [Fact]
    public async Task ProfitOverview_JanuaryProfitIsSalesMinusExpenses()
    {
        var table = await BuildTableAsync(new ProfitOverviewExport());

        // Expenses are 8,000 + 11,000 + 14,000 + 17,000 = 50,000
        Assert.Equal(
            ["Jan 2026", Dollars(110000), Dollars(50000), Dollars(60000)],
            table.Rows[0]);
    }

    [Fact]
    public async Task DepartmentExpenses_MonthlyTotalsAddUpAllDepartments()
    {
        var table = await BuildTableAsync(new DepartmentExpensesExport());

        // January: 8,000 + 11,000 + 14,000 + 17,000.
        // February: each department is 500 higher, so 2,000 more in total.
        Assert.Equal(Dollars(50000), table.Rows[0].Last());
        Assert.Equal(Dollars(52000), table.Rows[1].Last());
    }

    [Fact]
    public async Task AllReports_CoverTwelveMonthsWithAYearTotal()
    {
        var sales = await BuildTableAsync(new RegionalSalesExport());
        var expenses = await BuildTableAsync(new DepartmentExpensesExport());
        var profit = await BuildTableAsync(new ProfitOverviewExport());

        Assert.All([sales, expenses, profit], t => Assert.Equal(12, t.Rows.Count));
        Assert.Equal(Dollars(1518000), sales.Footer.Last());
        Assert.Equal(Dollars(624000), expenses.Footer.Last());
        Assert.Equal(
            ["Total", Dollars(1518000), Dollars(624000), Dollars(894000)],
            profit.Footer);
    }

    private async Task<List<SummaryItem>> BuildSummaryAsync(int reportId)
    {
        var dbFactory = app.Services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        using var db = await dbFactory.CreateDbContextAsync();
        return await ReportSummary.BuildAsync(reportId, db);
    }

    // The key numbers shown on the summary cards, worked out by hand from the sample data.
    [Fact]
    public async Task RegionalSalesSummary_ShowsCorrectKeyNumbers()
    {
        var summary = await BuildSummaryAsync(1);

        Assert.Equal(
            [
                new("Total sales", Dollars(1518000), "Across 12 months"),
                new("Best month", "Dec 2026", $"{Dollars(143000)} in sales"),
                new("Top region", "West", $"{Dollars(469500)} in sales")
            ],
            summary);
    }

    [Fact]
    public async Task DepartmentExpensesSummary_ShowsCorrectKeyNumbers()
    {
        var summary = await BuildSummaryAsync(2);

        Assert.Equal(
            [
                new("Total expenses", Dollars(624000), "Across 12 months"),
                new("Monthly average", Dollars(52000), "All departments"),
                new("Highest department", "HR", $"{Dollars(210000)} in expenses")
            ],
            summary);
    }

    [Fact]
    public async Task ProfitOverviewSummary_ShowsCorrectKeyNumbers()
    {
        var summary = await BuildSummaryAsync(3);

        // 894,000 / 1,518,000 = 58.9%. December has the highest profit: 143,000 - 54,000.
        Assert.Equal(
            [
                new("Total profit", Dollars(894000), $"From {Dollars(1518000)} in sales"),
                new("Profit margin", "58.9%", "Profit divided by sales"),
                new("Best month", "Dec 2026", $"{Dollars(89000)} in profit")
            ],
            summary);
    }

    [Fact]
    public async Task UnknownReport_HasNoSummary()
    {
        Assert.Empty(await BuildSummaryAsync(99));
    }
}

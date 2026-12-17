using Microsoft.EntityFrameworkCore;
using ReportingDashboard.Data;

namespace ReportingDashboard.Reports;

// One key number shown above a report, such as "Total sales".
public record SummaryItem(string Label, string Value, string Detail);

// Works out the key numbers for each report.
public static class ReportSummary
{
    public static async Task<List<SummaryItem>> BuildAsync(int reportId, ApplicationDbContext db) =>
        reportId switch
        {
            1 => RegionalSales(await db.SalesRecords.ToListAsync()),
            2 => DepartmentExpenses(await db.ExpenseRecords.ToListAsync()),
            3 => ProfitOverview(await db.SalesRecords.ToListAsync(), await db.ExpenseRecords.ToListAsync()),
            _ => []
        };

    private static List<SummaryItem> RegionalSales(List<SalesRecord> sales)
    {
        if (sales.Count == 0) return [];

        var months = sales.GroupBy(s => s.Month).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount));
        var bestMonth = months.MaxBy(m => m.Value);
        var topRegion = sales.GroupBy(s => s.Region).MaxBy(g => g.Sum(s => s.Amount))!;

        return
        [
            new("Total sales", $"{sales.Sum(s => s.Amount):C0}", $"Across {months.Count} months"),
            new("Best month", $"{bestMonth.Key:MMM yyyy}", $"{bestMonth.Value:C0} in sales"),
            new("Top region", topRegion.Key, $"{topRegion.Sum(s => s.Amount):C0} in sales")
        ];
    }

    private static List<SummaryItem> DepartmentExpenses(List<ExpenseRecord> expenses)
    {
        if (expenses.Count == 0) return [];

        var total = expenses.Sum(e => e.Amount);
        var monthCount = expenses.Select(e => e.Month).Distinct().Count();
        var topDepartment = expenses.GroupBy(e => e.Department).MaxBy(g => g.Sum(e => e.Amount))!;

        return
        [
            new("Total expenses", $"{total:C0}", $"Across {monthCount} months"),
            new("Monthly average", $"{total / monthCount:C0}", "All departments"),
            new("Highest department", topDepartment.Key, $"{topDepartment.Sum(e => e.Amount):C0} in expenses")
        ];
    }

    private static List<SummaryItem> ProfitOverview(List<SalesRecord> sales, List<ExpenseRecord> expenses)
    {
        var totalSales = sales.Sum(s => s.Amount);
        if (totalSales == 0) return [];

        var profit = totalSales - expenses.Sum(e => e.Amount);
        var bestMonth = sales.GroupBy(s => s.Month)
            .Select(g => (Month: g.Key, Profit: g.Sum(s => s.Amount)
                - expenses.Where(e => e.Month == g.Key).Sum(e => e.Amount)))
            .MaxBy(m => m.Profit);

        return
        [
            new("Total profit", $"{profit:C0}", $"From {totalSales:C0} in sales"),
            new("Profit margin", $"{profit / totalSales * 100:0.0}%", "Profit divided by sales"),
            new("Best month", $"{bestMonth.Month:MMM yyyy}", $"{bestMonth.Profit:C0} in profit")
        ];
    }
}

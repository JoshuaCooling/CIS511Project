using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using ReportingDashboard.Components.Charts;
using ReportingDashboard.Data;

namespace ReportingDashboard.Reports;

// What to draw on a report's chart. Used by both the report page and the PDF.
public record ReportChart(
    string Title,
    List<DateOnly> Months,
    List<ChartSeries> Series,
    ChartSeries? Line = null)
{
    public static async Task<ReportChart?> BuildAsync(int reportId, ApplicationDbContext db) =>
        reportId switch
        {
            1 => Stacked("Monthly sales by region", await db.SalesRecords.ToListAsync(),
                s => s.Month, s => s.Region, s => s.Amount),
            2 => Stacked("Monthly expenses by department", await db.ExpenseRecords.ToListAsync(),
                e => e.Month, e => e.Department, e => e.Amount),
            3 => Profit(await db.SalesRecords.ToListAsync(), await db.ExpenseRecords.ToListAsync()),
            _ => null
        };

    // One series per group (region or department), colored in a fixed order.
    private static ReportChart Stacked<T>(
        string title,
        List<T> records,
        Func<T, DateOnly> month,
        Func<T, string> group,
        Func<T, decimal> amount)
    {
        var months = records.Select(month).Distinct().Order().ToList();
        var series = records.Select(group).Distinct()
            .Select((g, i) => new ChartSeries(
                g,
                months.Select(m => records.Where(r => month(r) == m && group(r) == g).Sum(amount)).ToList(),
                ChartColors.Ordered[i % ChartColors.Ordered.Length]))
            .ToList();

        return new ReportChart(title, months, series);
    }

    // Sales and expenses side by side, with profit drawn as a line.
    private static ReportChart Profit(List<SalesRecord> sales, List<ExpenseRecord> expenses)
    {
        var months = sales.Select(s => s.Month).Union(expenses.Select(e => e.Month)).Order().ToList();
        var salesTotals = months.Select(m => sales.Where(s => s.Month == m).Sum(s => s.Amount)).ToList();
        var expenseTotals = months.Select(m => expenses.Where(e => e.Month == m).Sum(e => e.Amount)).ToList();

        return new ReportChart(
            "Monthly sales, expenses, and profit",
            months,
            [
                new("Sales", salesTotals, ChartColors.Blue),
                new("Expenses", expenseTotals, ChartColors.Orange)
            ],
            new("Profit", salesTotals.Zip(expenseTotals, (s, e) => s - e).ToList(), ChartColors.Aqua));
    }

    // The settings for the BarChart component.
    public Dictionary<string, object?> ToParameters() => new()
    {
        ["Title"] = Title,
        ["Labels"] = Months.Select(m => m.ToString("MMM")).ToList(),
        ["TooltipLabels"] = Months.Select(m => m.ToString("MMM yyyy")).ToList(),
        ["Series"] = Series,
        ["Line"] = Line,
        ["Stacked"] = Line is null
    };

    // Draws the BarChart component outside of a page and returns its SVG for the PDF.
    public async Task<string> RenderSvgAsync(IServiceProvider services, ILoggerFactory loggerFactory)
    {
        await using var renderer = new HtmlRenderer(services, loggerFactory);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<BarChart>(ParameterView.FromDictionary(ToParameters())))
                .ToHtmlString());

        var svg = html[html.IndexOf("<svg")..(html.IndexOf("</svg>") + "</svg>".Length)];

        // Blazor adds attributes like "b-x1y2z3" for scoped CSS, which are not valid in an SVG file.
        svg = Regex.Replace(svg, @"\sb-[a-z0-9]+(?=[\s/>])", "");
        return svg.Replace("<svg", "<svg xmlns=\"http://www.w3.org/2000/svg\" font-family=\"Lato\"");
    }
}

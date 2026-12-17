using System.Net;
using ClosedXML.Excel;

namespace ReportingDashboard.Tests;

// Sample users: 1 = Employee, 3 = Manager, 4 = Executive.
public class ReportAccessTests(TestApp app) : IClassFixture<TestApp>
{
    [Theory]
    [InlineData(1, true, false, false)]
    [InlineData(3, true, true, false)]
    [InlineData(4, true, true, true)]
    public async Task ReportsPage_ListsOnlyPermittedReports(
        int userId, bool sales, bool expenses, bool profit)
    {
        var response = await app.GetAsync("/reports", userId);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(sales, html.Contains("Regional Sales"));
        Assert.Equal(expenses, html.Contains("Department Expenses"));
        Assert.Equal(profit, html.Contains("Profit Overview"));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(4, true)]
    public async Task HomePage_ShowsProfitOnlyWhenPermitted(int userId, bool profit)
    {
        var response = await app.GetAsync("/", userId);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Total sales", html);
        Assert.Equal(profit, html.Contains("Total profit"));
    }

    [Fact]
    public async Task PermittedReport_ShowsTheData()
    {
        var response = await app.GetAsync("/reports/profit-overview", userId: 4);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("<table", html);
        Assert.DoesNotContain("Access denied", html);
    }

    [Fact]
    public async Task RestrictedReport_ShowsAccessDeniedAndNoData()
    {
        var response = await app.GetAsync("/reports/profit-overview", userId: 1);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Access denied", html);
        Assert.DoesNotContain("<table", html);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(999)]
    public async Task MissingOrInvalidUser_IsTreatedAsEmployee(int? userId)
    {
        var response = await app.GetAsync("/reports", userId);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Viewing as <strong>Jordan Lee (Employee)</strong>", html);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    public async Task PermittedExport_ReturnsPdf(int reportId, int userId)
    {
        var response = await app.GetAsync($"/reports/{reportId}/pdf", userId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ExcelExport_SavesAmountsAsNumbers()
    {
        var response = await app.GetAsync("/reports/1/excel", userId: 1);
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());

        // Row 6 is January and column 6 is the total for all regions.
        Assert.Equal(110000, workbook.Worksheet(1).Cell(6, 6).GetDouble());
    }

    [Theory]
    [InlineData("/reports/3/pdf")]
    [InlineData("/reports/3/excel")]
    public async Task RestrictedExport_IsForbidden(string url)
    {
        var response = await app.GetAsync(url, userId: 1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // Managers sit between employees and executives: expenses yes, profit no.
    [Theory]
    [InlineData("/reports/department-expenses", true)]
    [InlineData("/reports/profit-overview", false)]
    public async Task Manager_SeesExpensesButNotProfit(string url, bool permitted)
    {
        var response = await app.GetAsync(url, userId: 3);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(permitted, html.Contains("<table"));
        Assert.Equal(!permitted, html.Contains("Access denied"));
    }

    [Theory]
    [InlineData("/reports/2/pdf")]
    [InlineData("/reports/2/excel")]
    public async Task Employee_CannotExportExpenses(string url)
    {
        var response = await app.GetAsync(url, userId: 1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/reports/3/pdf")]
    [InlineData("/reports/3/excel")]
    public async Task Manager_CannotExportProfit(string url)
    {
        var response = await app.GetAsync(url, userId: 3);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    public async Task PermittedExport_ReturnsExcel(int reportId, int userId)
    {
        var response = await app.GetAsync($"/reports/{reportId}/excel", userId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            response.Content.Headers.ContentType?.MediaType);
    }

    // FR4: each listed report shows its title, description, and category.
    [Theory]
    [InlineData("Regional Sales", "Monthly sales total by region.", "Sales")]
    [InlineData("Department Expenses", "Monthly expenses by department.", "Finance")]
    [InlineData("Profit Overview", "Company-wide sales compared to expenses.", "Executive")]
    public async Task ReportsPage_ShowsTitleDescriptionAndCategory(
        string title, string description, string category)
    {
        var response = await app.GetAsync("/reports", userId: 4);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains($"<h5 class=\"mb-1\">{title}</h5>", html);
        Assert.Contains($"<p class=\"mb-1\">{description}</p>", html);
        Assert.Matches($"<small class=\"text-muted\">\\s*{category}\\s*</small>", html);
    }

    // FR14: exported files are named after the report title and today's date.
    [Theory]
    [InlineData(1, "pdf", "Regional-Sales")]
    [InlineData(3, "pdf", "Profit-Overview")]
    [InlineData(2, "excel", "Department-Expenses")]
    public async Task Export_FileNameUsesTitleAndDate(int reportId, string format, string title)
    {
        var response = await app.GetAsync($"/reports/{reportId}/{format}", userId: 4);
        var extension = format == "pdf" ? "pdf" : "xlsx";

        var disposition = response.Content.Headers.ContentDisposition;
        Assert.Equal("attachment", disposition?.DispositionType);
        Assert.Equal(
            $"{title}-{DateTime.Now:yyyy-MM-dd}.{extension}",
            disposition?.FileNameStar ?? disposition?.FileName?.Trim('"'));
    }

    [Theory]
    [InlineData("/reports/99/pdf")]
    [InlineData("/reports/99/excel")]
    public async Task UnknownReport_ReturnsNotFound(string url)
    {
        var response = await app.GetAsync(url, userId: 4);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

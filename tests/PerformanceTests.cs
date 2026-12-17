using System.Diagnostics;
using System.Net;

namespace ReportingDashboard.Tests;

// NFR6 and NFR7: time limits, measured with the sample data and the application
// running locally. Each test makes one request first so that start-up time is not counted.
public class PerformanceTests(TestApp app) : IClassFixture<TestApp>
{
    private async Task<TimeSpan> TimeRequestAsync(string url)
    {
        await app.GetAsync(url, userId: 4);

        var timer = Stopwatch.StartNew();
        var response = await app.GetAsync(url, userId: 4);
        await response.Content.ReadAsByteArrayAsync();
        timer.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return timer.Elapsed;
    }

    [Theory]
    [InlineData("/reports/regional-sales")]
    [InlineData("/reports/department-expenses")]
    [InlineData("/reports/profit-overview")]
    public async Task ReportPage_DisplaysWithinThreeSeconds(string url)
    {
        var elapsed = await TimeRequestAsync(url);

        Assert.True(elapsed < TimeSpan.FromSeconds(3), $"{url} took {elapsed.TotalSeconds:0.00} s");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task PdfExport_IsReadyWithinFiveSeconds(int reportId)
    {
        var elapsed = await TimeRequestAsync($"/reports/{reportId}/pdf");

        Assert.True(elapsed < TimeSpan.FromSeconds(5), $"Report {reportId} PDF took {elapsed.TotalSeconds:0.00} s");
    }
}

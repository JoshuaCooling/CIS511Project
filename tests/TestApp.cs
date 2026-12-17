using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using ReportingDashboard.Services;

namespace ReportingDashboard.Tests;

// Runs the dashboard in memory with its own temporary database.
public class TestApp : WebApplicationFactory<ActiveUserService>
{
    private readonly string dbPath = Path.Combine(
        Path.GetTempPath(), $"reporting-tests-{Guid.NewGuid()}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"DataSource={dbPath}");

    // Requests a page as one of the sample users, or with no user selected.
    public Task<HttpResponseMessage> GetAsync(string url, int? userId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (userId is not null)
        {
            request.Headers.Add("Cookie", $"{ActiveUserService.CookieName}={userId}");
        }
        return CreateClient().SendAsync(request);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(dbPath);
    }
}

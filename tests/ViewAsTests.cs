using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReportingDashboard.Tests;

// Checks the "View as" form that switches which sample user the dashboard shows.
public partial class ViewAsTests(TestApp app) : IClassFixture<TestApp>
{
    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    // A client that keeps cookies between requests and does not follow redirects,
    // so each test can look at the redirect the form sends back.
    private HttpClient NewClient() => app.CreateClient(
        new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    // Loads a page to get the form's anti-forgery token, then submits the form.
    private static async Task<HttpResponseMessage> SubmitViewAsAsync(
        HttpClient client, int userId, string? returnUrl)
    {
        var page = await client.GetStringAsync("/");
        var token = TokenPattern().Match(page).Groups[1].Value;

        var fields = new Dictionary<string, string>
        {
            ["userId"] = userId.ToString(),
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token)
        };
        if (returnUrl is not null)
        {
            fields["returnUrl"] = returnUrl;
        }

        return await client.PostAsync("/view-as", new FormUrlEncodedContent(fields));
    }

    [Fact]
    public async Task ViewAs_SwitchesTheActiveUser()
    {
        var client = NewClient();

        await SubmitViewAsAsync(client, userId: 4, returnUrl: "/reports");
        var html = await client.GetStringAsync("/reports");

        Assert.Contains("Viewing as <strong>Morgan Reyes (Executive)</strong>", html);
        Assert.Contains("Profit Overview", html);
    }

    [Fact]
    public async Task ViewAs_ReturnsToThePageTheUserWasOn()
    {
        var response = await SubmitViewAsAsync(NewClient(), userId: 3, returnUrl: "/reports");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/reports", response.Headers.Location?.OriginalString);
    }

    // A return address pointing at another website must not be followed.
    [Theory]
    [InlineData("https://evil.example.com")]
    [InlineData("//evil.example.com")]
    [InlineData("/\\evil.example.com")]
    [InlineData(null)]
    public async Task ViewAs_UnsafeOrMissingReturnUrl_GoesHome(string? returnUrl)
    {
        var response = await SubmitViewAsAsync(NewClient(), userId: 3, returnUrl);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    // The form is protected against cross-site request forgery.
    [Fact]
    public async Task ViewAs_WithoutAntiforgeryToken_IsRejected()
    {
        var response = await NewClient().PostAsync("/view-as", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["userId"] = "4", ["returnUrl"] = "/" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

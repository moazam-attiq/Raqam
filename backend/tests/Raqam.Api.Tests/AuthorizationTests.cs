using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Raqam.Api.Tests;

public class AuthorizationTests(TestHostFactory factory) : IClassFixture<TestHostFactory>
{
    [Theory]
    [InlineData("/api/v1/savings-goals")]
    [InlineData("/api/v1/debts")]
    public async Task M8_routes_require_authentication(string path)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/reports/cash-flow")]
    [InlineData("/api/v1/reports/budget-performance")]
    [InlineData("/api/v1/exports/transactions")]
    [InlineData("/api/v1/exports/report")]
    [InlineData("/api/v1/exports/transactions?format=xlsx")]
    [InlineData("/api/v1/exports/report?format=xlsx&type=cash-flow&from=2026-01-01&to=2026-01-31")]
    [InlineData("/api/v1/exports/transactions?format=pdf")]
    [InlineData("/api/v1/exports/report?format=pdf&type=cash-flow&from=2026-01-01&to=2026-01-31")]
    public async Task M9_financial_downloads_and_reports_require_authentication(string path)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/v1/notifications")]
    [InlineData("GET", "/api/v1/notification-preferences")]
    [InlineData("POST", "/api/v1/notifications/refresh")]
    [InlineData("POST", "/api/v1/notifications/read-all")]
    [InlineData("POST", "/api/v1/notifications/11111111-1111-1111-1111-111111111111/read")]
    [InlineData("PUT", "/api/v1/notification-preferences")]
    public async Task Notification_routes_require_authentication(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutAuthentication_ReturnsUnauthorized()
    {
        // The global fallback policy (Program.cs) requires authentication on every
        // endpoint unless explicitly exempted; this is the one endpoint that reads
        // back the authenticated user, so it's the simplest place to prove the policy
        // is actually enforced rather than just configured.
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

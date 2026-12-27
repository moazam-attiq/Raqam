using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Raqam.Api.Tests;

public class HealthEndpointTests(TestHostFactory factory) : IClassFixture<TestHostFactory>
{
    [Fact]
    public async Task Health_ReturnsOk_WhenDatabaseIsReachable()
    {
        // This talks to the real local PostgreSQL database configured via user-secrets —
        // there is no fake/in-memory provider substituted here. If the database in
        // ConnectionStrings:Default isn't reachable, this test fails for that reason, not
        // because of a code regression.
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
    }
    [Fact]
    public async Task Lightweight_liveness_is_public_and_not_cached()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }
}

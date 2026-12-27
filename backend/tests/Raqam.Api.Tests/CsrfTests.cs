using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Raqam.Api.Contracts.Auth;
using Raqam.Infrastructure.Identity;
using Xunit;

namespace Raqam.Api.Tests;

// Each case signs in a separate user, but TestServer requests share one IP.
// Use the existing test-only login allowance; RateLimitingTests keeps the real limit.
public class CsrfTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Exercise the CSRF filter (D018) on authenticated, unsafe-verb endpoints — login
    // itself is deliberately exempt. Use a throwaway user created directly via UserManager
    // rather than the real seed credentials, which live only in the user's own secrets.
    private const string Password = "Csrf-Test-Password-1!";

    [Theory]
    [InlineData("/api/v1/savings-goals")]
    [InlineData("/api/v1/debts")]
    public async Task M8_writes_require_csrf_token(string path)
    {
        using var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();
        try
        {
            await LoginAsync(client, email);
            // Valid request shapes: a missing CSRF token, not validation, must reject them.
            object payload = path.EndsWith("savings-goals", StringComparison.Ordinal)
                ? new { name = "Test goal", targetAmount = 500m }
                : new { requestId = Guid.NewGuid(), direction = "Borrowed", personName = "Friend",
                    originalAmount = 500m, transactionDate = DateOnly.FromDateTime(DateTime.UtcNow), accountId = Guid.NewGuid() };
            var response = await client.PostAsJsonAsync(path, payload);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally { await DeleteTestUserAsync(email); }
    }

    [Theory]
    [InlineData("/api/v1/notifications/refresh")]
    [InlineData("/api/v1/notifications/read-all")]
    [InlineData("/api/v1/notifications/11111111-1111-1111-1111-111111111111/read")]
    public async Task NotificationMutations_WithoutCsrfToken_AreRejected(string path)
    {
        using var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();
        try
        {
            await LoginAsync(client, email);
            using var response = await client.PostAsync(path, null);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally { await DeleteTestUserAsync(email); }
    }

    [Theory]
    [InlineData("/api/v1/push/subscribe")]
    [InlineData("/api/v1/push/status")]
    [InlineData("/api/v1/push/unsubscribe")]
    public async Task PushRequests_WithoutCsrfToken_AreRejected(string path)
    {
        using var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();
        try
        {
            await LoginAsync(client, email);

            // These actions require JSON bodies. Provide valid subscription data so MVC
            // cannot short-circuit with a media-type or model-validation error before CSRF.
            const string endpoint = "https://fcm.googleapis.com/fcm/send/csrf-test";
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var point = key.ExportParameters(false).Q;
            static string Encode(byte[] bytes) =>
                Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            object payload = path.EndsWith("/subscribe", StringComparison.Ordinal)
                ? new { endpoint, keys = new { p256dh = Encode([4, ..point.X!, ..point.Y!]), auth = Encode(RandomNumberGenerator.GetBytes(16)) } }
                : new { endpoint };

            using var response = await client.PostAsJsonAsync(path, payload);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("A valid CSRF token is required.", await response.Content.ReadAsStringAsync());
        }
        finally { await DeleteTestUserAsync(email); }
    }

    [Fact]
    public async Task NotificationPreferences_WithoutCsrfToken_AreRejected()
    {
        using var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();
        try
        {
            await LoginAsync(client, email);
            using var response = await client.PutAsJsonAsync("/api/v1/notification-preferences", Raqam.Domain.Notifications.NotificationSettings.Default);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally { await DeleteTestUserAsync(email); }
    }

    [Fact]
    public async Task Logout_WithoutCsrfToken_IsRejected()
    {
        var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();

        try
        {
            await LoginAsync(client, email);

            var response = await client.PostAsync("/api/v1/auth/logout", content: null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            await DeleteTestUserAsync(email);
        }
    }

    [Fact]
    public async Task Logout_WithValidCsrfToken_Succeeds()
    {
        var client = CreateHttpsClient();
        var email = await CreateTestUserAsync();

        try
        {
            await LoginAsync(client, email);

            var tokenResponse = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/v1/auth/csrf-token");

            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
            request.Headers.Add("X-CSRF-TOKEN", tokenResponse!.token);
            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        finally
        {
            await DeleteTestUserAsync(email);
        }
    }

    // The auth and antiforgery cookies are both Secure (D016/D018), and HttpClient's cookie
    // container only stores/sends Secure cookies over an https-looking base address — the
    // in-memory TestServer doesn't need a real certificate for this to work.
    private HttpClient CreateHttpsClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();
    }

    private async Task<string> CreateTestUserAsync()
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var email = $"csrf-test-{Guid.NewGuid():N}@example.test";
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };

        var result = await userManager.CreateAsync(user, Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to create test user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        return email;
    }

    private async Task DeleteTestUserAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            await userManager.DeleteAsync(user);
        }
    }

    private record CsrfTokenResponse(string token);
}

using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Raqam.Api.Services.Push;
using Raqam.Application.Notifications;
using Raqam.Application.PushNotifications;
using Raqam.Domain.Common;
using Raqam.Domain.Notifications;
using Raqam.Infrastructure.Persistence;
using Xunit;

namespace Raqam.Api.Tests;

public sealed class PushTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Root = "/api/v1/push";
    private static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static (string Public, string Private) Keys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var p = key.ExportParameters(true);
        return (Encode([4, .. p.Q.X!, .. p.Q.Y!]), Encode(p.D!));
    }

    [Theory]
    [InlineData("http://fcm.googleapis.com/send/test")]
    [InlineData("https://127.0.0.1/send/test")]
    [InlineData("https://169.254.169.254/send/test")]
    [InlineData("https://fcm.googleapis.com.evil.test/send")]
    [InlineData("https://fcm.googleapis.com@evil.test/send")]
    [InlineData("https://fcm.googleapis.com:444/send")]
    [InlineData("https://fcm.googleapis.com/send#fragment")]
    public void Rejects_unsafe_push_endpoints(string endpoint) =>
        Assert.Throws<DomainException>(() => BrowserPushValidation.NormalizeEndpoint(endpoint));

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/test")]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/test")]
    [InlineData("https://web.push.apple.com/test")]
    public void Accepts_supported_endpoints(string endpoint) =>
        Assert.Equal(endpoint, BrowserPushValidation.NormalizeEndpoint(endpoint));

    [Fact]
    public void Validates_keys_and_keeps_payload_generic()
    {
        var keys = Keys();
        var request = new RegisterPushRequest("https://fcm.googleapis.com/fcm/send/test",
            new(keys.Public, Encode(RandomNumberGenerator.GetBytes(16))));
        Assert.Equal(request.Endpoint, BrowserPushValidation.Validate(request).Endpoint);
        Assert.Throws<DomainException>(() => BrowserPushValidation.Validate(request with { Keys = new(keys.Public, "abc") }));
        var options = new WebPushOptions { Enabled = true, PublicKey = keys.Public, PrivateKey = keys.Private, Subject = "mailto:push@example.test" };
        Assert.True(options.IsValid());
        options.PublicKey = Keys().Public;
        Assert.False(options.IsValid());
        var id = Guid.NewGuid();
        Assert.Equal($"{{\"id\":\"{id}\",\"title\":\"Raqam\",\"body\":\"You have a new notification. Open Raqam to view it.\"}}", WebPushSender.Payload(id));
    }

    [Fact]
    public async Task Anonymous_configuration_is_rejected()
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Root + "/configuration")).StatusCode);
    }

    [Fact]
    public async Task Registration_is_idempotent_private_owner_scoped_and_revocable()
    {
        var keys = Keys();
        using var enabled = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<WebPushOptions>(o =>
            {
                o.Enabled = true; o.WorkerEnabled = false;
                o.PublicKey = keys.Public; o.PrivateKey = keys.Private; o.Subject = "mailto:push@example.test";
            })));
        await using var first = await TestApiClient.CreateAsync(enabled, "pushowner");
        await using var other = await TestApiClient.CreateAsync(enabled, "pushother");
        var endpoint = "https://fcm.googleapis.com/fcm/send/" + Guid.NewGuid();
        var request = new RegisterPushRequest(endpoint, new(keys.Public, Encode(RandomNumberGenerator.GetBytes(16))));
        var lookup = new PushEndpointRequest(endpoint);
        var config = await first.GetAsync<PushConfigurationResponse>(Root + "/configuration");
        Assert.Equal(keys.Public, config.PublicKey);
        Assert.True(config.Enabled);
        Assert.False(config.WorkerEnabled);
        var registered = await first.SendAsync<PushRegistrationResponse>(HttpMethod.Post, Root + "/subscribe", request, HttpStatusCode.OK);
        var repeated = await first.SendAsync<PushRegistrationResponse>(HttpMethod.Post, Root + "/subscribe", request, HttpStatusCode.OK);
        Assert.True(registered.Registered);
        Assert.Equal(registered.Id, repeated.Id);
        Assert.False((await other.SendAsync<PushRegistrationResponse>(HttpMethod.Post, Root + "/status", lookup, HttpStatusCode.OK)).Registered);
        Assert.Equal(HttpStatusCode.Conflict, await other.StatusAsync(HttpMethod.Post, Root + "/subscribe", request));
        Assert.Equal(HttpStatusCode.NoContent, await other.StatusAsync(HttpMethod.Post, Root + "/unsubscribe", lookup));
        Assert.True((await first.SendAsync<PushRegistrationResponse>(HttpMethod.Post, Root + "/status", lookup, HttpStatusCode.OK)).Registered);
        await using (var scope = enabled.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RaqamDbContext>();
            var stored = await db.PushSubscriptions.SingleAsync(s => s.Id == registered.Id);
            Assert.Equal(BrowserPushValidation.HashEndpoint(endpoint), stored.EndpointHash);
            Assert.DoesNotContain(endpoint, stored.ProtectedCredentials);
            Assert.DoesNotContain(request.Keys!.Auth!, stored.ProtectedCredentials);
        }
        Assert.Equal(HttpStatusCode.NoContent, await first.StatusAsync(HttpMethod.Post, Root + "/unsubscribe", lookup));
        Assert.False((await first.SendAsync<PushRegistrationResponse>(HttpMethod.Post, Root + "/status", lookup, HttpStatusCode.OK)).Registered);
    }

    [Fact]
    public async Task Evaluation_works_without_an_authenticated_http_request()
    {
        await using var user = await TestApiClient.CreateAsync(factory, "pushevaluator");
        var cash = await user.CreateAccountAsync("Cash", 1000m);
        var category = await user.CreateCategoryAsync("Food", Raqam.Domain.Categories.CategoryType.Expense);
        var today = Raqam.Application.Common.PakistanCalendar.Today(TimeProvider.System);
        await user.SendAsync<Raqam.Application.Budgets.BudgetResponse>(HttpMethod.Post, "/api/v1/budgets",
            new Raqam.Application.Budgets.CreateBudgetRequest(today.Year, today.Month, 100m, category.Id), HttpStatusCode.Created);
        await user.CreateTransactionAsync(Raqam.Domain.Transactions.TransactionType.Expense, 85m, today, cash.Id, categoryId: category.Id);
        await using var scope = factory.Services.CreateAsyncScope();
        var evaluator = scope.ServiceProvider.GetRequiredService<NotificationEvaluator>();
        Assert.Equal(1, (await evaluator.RefreshForOwnerAsync(user.UserId, default)).CreatedCount);
        Assert.Equal(0, (await evaluator.RefreshForOwnerAsync(user.UserId, default)).CreatedCount);
    }

    [Fact]
    public async Task Queue_deduplicates_and_tracks_attempts_without_contacting_a_provider()
    {
        await using var user = await TestApiClient.CreateAsync(factory, "pushqueue");
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPushRepository>();
        var notices = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<RaqamDbContext>();
        var now = DateTime.UtcNow;
        var id = await repository.RegisterAsync(user.UserId, BrowserPushValidation.HashEndpoint("https://fcm.googleapis.com/fcm/send/" + Guid.NewGuid()),
            "test-protected-value", now.AddMinutes(-1), default);
        var related = Guid.NewGuid();
        var notice = Notification.Create(user.UserId, NotificationType.BudgetWarning, "Test", "Test", related, "push-test-" + related, now);
        await notices.InsertNewAsync(user.UserId, [notice], default);
        // Global queue reconciliation is rolled back, so even on a shared local dev
        // database the test cannot persist deliveries for other opted-in owners.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await repository.EnqueueAsync(now, default);
        await repository.EnqueueAsync(now, default);
        var row = Assert.Single(await db.PushDeliveries.Where(d => d.SubscriptionId == id).ToListAsync());
        var pending = new PendingPushDelivery(id, row.NotificationId, "test-protected-value", 0);
        Assert.True(await repository.RecordAttemptAsync(pending, now.AddMinutes(1), default));
        Assert.False(await repository.RecordAttemptAsync(pending, now.AddMinutes(1), default));
        await repository.CompleteAsync(pending, now, true, default);
        var updated = await db.PushDeliveries.AsNoTracking().SingleAsync(d => d.SubscriptionId == id);
        Assert.Equal(1, updated.Attempts);
        Assert.NotNull(updated.DeliveredAtUtc);
        await transaction.RollbackAsync();
    }
}

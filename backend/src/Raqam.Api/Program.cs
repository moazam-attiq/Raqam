using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Raqam.Api.Security;
using Raqam.Api.Services.Push;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Raqam.Api.ErrorHandling;
using Raqam.Api.HealthChecks;
using Raqam.Api.Services;
using Raqam.Api.Services.Recurring;
using Raqam.Api.Startup;
using Raqam.Api.Validation;
using Raqam.Application.Accounts;
using Raqam.Application.Budgets;
using Raqam.Application.Dashboard;
using Raqam.Application.Reports;
using Raqam.Application.Exports;
using Raqam.Application.Categories;
using Raqam.Application.Debts;
using Raqam.Application.SavingsGoals;
using Raqam.Application.Imports;
using Raqam.Application.Notifications;
using Raqam.Application.RecurringTransactions;
using Raqam.Application.Ledger;
using Raqam.Application.Transactions;
using Raqam.Application.Common;
using Raqam.Infrastructure;

// Project owner confirmed Community License eligibility (D075); configure before any PDF export.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
ProductionSecurity? production = null;
if (builder.Environment.IsProduction())
{
    ProductionSecurity.ValidateRuntime();
    production = ProductionSecurity.Read(builder.Configuration);
    builder.Services.AddSingleton(production);
    production.ConfigureProxy(builder.Services);
}

// Structured console logging: single-line with timestamps while developing (readable in a
// terminal), JSON lines once hosted (easy for Render/any log collector to parse). No extra
// package needed — both formatters ship with the ASP.NET Core SDK.
builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddSimpleConsole(options =>
    {
        options.SingleLine = true;
        options.TimestampFormat = "HH:mm:ss ";
    });
}
else
{
    builder.Logging.AddJsonConsole();
}

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<ValidationFilter>();

        // The cookie-based session (D016) needs SameSite=None to work cross-site with the
        // Vercel frontend, which rules out SameSite as a CSRF defense on its own — every
        // unsafe-verb action needs a validated antiforgery token unless it opts out
        // explicitly with [SkipCsrfValidation] (D018). A project-written filter, not the
        // built-in AutoValidateAntiforgeryTokenAttribute — that one needs MVC's view-engine
        // DI registrations (AddControllersWithViews), which this API-only project doesn't
        // have, and throws at request time without them. See CsrfFilter for details.
        options.Filters.Add<CsrfFilter>();
    })
    // Enums travel as their names ("Expense", "BankAccount"), not numbers: readable in the
    // API, stable if the enum is ever reordered, and a left-out value cannot pass as 0.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Request validators live next to their request records in Raqam.Application (D013's
// consequence), plus any in this assembly (the auth requests).
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddValidatorsFromAssemblyContaining<AccountService>();

// Use cases (D025): plain scoped classes, one per feature area. They depend on the
// repository interfaces that AddInfrastructure binds, and on ICurrentUser below.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<LedgerService>();
builder.Services.AddScoped<BalanceGuard>();
builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<NotificationEvaluator>();
builder.Services.AddScoped<PushSubscriptionService>();
builder.Services.AddSingleton<IWebPushSender, WebPushSender>();
builder.Services.AddHostedService<PushWorker>();
builder.Services.AddOptions<WebPushOptions>().BindConfiguration("WebPush")
    .Validate(options => options.IsValid(), "WebPush configuration requires valid matching VAPID keys and a contact subject.")
    .ValidateOnStart();

// Persist protected keys independently of any container or paid volume.
KeyProtection.Configure(builder.Services, builder.Configuration, production is not null);
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<ImportService>();
builder.Services.AddScoped<SavingsGoalService>();
builder.Services.AddScoped<DebtService>();
builder.Services.AddScoped<RecurringTransactionService>();
builder.Services.AddScoped<RecurringOccurrenceGenerator>();
builder.Services.AddScoped<IRecurringOccurrenceProcessor>(services => services.GetRequiredService<RecurringOccurrenceGenerator>());
builder.Services.AddOptions<RecurringWorkerOptions>()
    .BindConfiguration(RecurringWorkerOptions.SectionName)
    .Validate(options => options.IntervalSeconds is >= 10 and <= 3600,
        "RecurringWorker:IntervalSeconds must be between 10 and 3600.")
    .ValidateOnStart();
builder.Services.AddSingleton<IRecurringScheduleRunner, RecurringScheduleRunner>();
builder.Services.AddHostedService<RecurringWorker>();

// Everything requires authentication unless explicitly marked [AllowAnonymous] or
// .AllowAnonymous() (business rule 4: every financial endpoint is owner-scoped, and an
// owner can only be established once someone is signed in).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

// Frontend (Vercel) and API (Render) are expected to be on different domains, and the
// cookie-based auth (D016) needs the browser to send credentials cross-site.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Resolves the authenticated owner for the current request (business rules 4 and 5).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Double-submit CSRF token: the frontend reads the token cookie, sends it back in the
// X-CSRF-TOKEN header on unsafe requests, and CsrfFilter above checks the two match
// (D018). Same SameSite/Secure settings as the auth cookie (D016), since both cross the
// same cross-site boundary.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    if (production is not null)
        ProductionSecurity.ConfigureHostCookie(options.Cookie, "Csrf");
});

// Slows down brute-force login attempts (spec §8.1), on top of Identity's per-account
// lockout (AddInfrastructure) which only kicks in after a known account is targeted —
// this also covers guessing against emails that don't exist. Keyed by IP rather than
// email so an attacker can't dodge it by cycling through addresses.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            // 5 per minute unless configured otherwise. The override exists only so the
            // integration tests, which sign in a fresh user per test, can raise it; the
            // rate-limit test itself runs against the default.
            PermitLimit = production is not null ? 5 : httpContext.RequestServices.GetRequiredService<IConfiguration>()
                .GetValue("RateLimiting:LoginPermitLimit", 5),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

builder.Services.AddInfrastructure(builder.Configuration);
if (production is not null)
{
    builder.Services.ConfigureApplicationCookie(options =>
        ProductionSecurity.ConfigureHostCookie(options.Cookie, "Session"));
    builder.Services.Configure<CookieAuthenticationOptions>(IdentityConstants.ExternalScheme, options =>
        ProductionSecurity.ConfigureHostCookie(options.Cookie, "External"));
    builder.Services.Configure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, options =>
        ProductionSecurity.ConfigureHostCookie(options.Cookie, "TwoFactor"));
    builder.Services.Configure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorRememberMeScheme, options =>
        ProductionSecurity.ConfigureHostCookie(options.Cookie, "Remember"));
}

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

builder.Services.AddOpenApi();

var app = builder.Build();

// Converts unhandled exceptions to a ProblemDetails response (see GlobalExceptionHandler).
if (production is { TrustedProxies.Count: > 0 }) app.UseForwardedHeaders();
app.UseMiddleware<ResponseSecurityMiddleware>();
app.UseExceptionHandler();

if (production is not null)
{
    // Native publish stages only the compiled frontend under wwwroot. No runtime Node
    // server, no Docker and no paid custom domain are necessary.
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = context =>
        {
            if (context.File.Name is "index.html" or "raqam-push-sw.js" or "manifest.webmanifest" or "theme-init.js")
                context.Context.Response.Headers.CacheControl = "no-cache";
        }
    });
}

app.UseRouting();
if (production is null) app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapControllers();

// The fallback policy above would otherwise require a login just to check whether the
// API itself is up — exempt health reporting.
app.MapHealthChecks("/health").AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();

if (production is not null)
{
    // Only browser navigation falls back to index.html; missing API endpoints and
    // service-worker/static assets must never return the SPA.
    app.MapFallback(async context =>
    {
        if (ResponseSecurityMiddleware.IsPrivateResponse(context.Request.Path)
            || !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!index.Exists)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.SendFileAsync(index, context.RequestAborted);
    }).AllowAnonymous();
    KeyProtection.Verify(app.Services);
}

using (var scope = app.Services.CreateScope())
{
    await DatabaseSeeder.SeedAsync(scope.ServiceProvider, app.Logger);
}

app.Run();

// Exposes the implicit top-level Program class to the test project so
// WebApplicationFactory<Program> can boot the app in-process.
public partial class Program;

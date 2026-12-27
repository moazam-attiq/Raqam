using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Raqam.Api.Security;
using Raqam.Infrastructure.Persistence.Security;
using Xunit;

namespace Raqam.Api.Tests;

public sealed class ProductionSecurityTests
{
    private const string Origin = "https://raqam.example.test";
    private static Dictionary<string, string?> Settings() => new()
    {
        ["Hosting:PublicOrigin"] = Origin,
        ["AllowedHosts"] = "raqam.example.test",
        ["ConnectionStrings:Default"] = "Host=database.example.test;Database=raqam;Username=test;Password=test-only;SSL Mode=VerifyFull"
    };

    [Fact]
    public void Production_accepts_exact_https_origin_and_verified_tls()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        var settings = ProductionSecurity.Read(config);
        Assert.Equal(Origin, settings.PublicOrigin);
        Assert.Empty(settings.TrustedProxies);
        Assert.True(settings.AllowsOrigin(Origin));
        Assert.False(settings.AllowsOrigin("https://attacker.example.test"));
    }

    [Theory]
    [InlineData("Hosting:PublicOrigin", "http://raqam.example.test")]
    [InlineData("Hosting:PublicOrigin", "https://raqam.example.test/path")]
    [InlineData("Hosting:PublicOrigin", "https://evil.example.test")]
    [InlineData("AllowedHosts", "*")]
    [InlineData("AllowedHosts", "*.example.test")]
    [InlineData("Cors:AllowedOrigins:0", "https://elsewhere.example.test")]
    [InlineData("Hosting:TrustedProxies:0", "0.0.0.0")]
    [InlineData("Hosting:TrustedProxies:0", "not-an-ip")]
    [InlineData("ConnectionStrings:Default", "Host=database.example.test;Database=raqam;Username=test;Password=test-only;SSL Mode=Require")]
    public void Production_refuses_unsafe_configuration(string key, string value)
    {
        var entries = Settings();
        entries[key] = value;
        var config = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
        Assert.Throws<InvalidOperationException>(() => ProductionSecurity.Read(config));
    }

    [Fact]
    public void Host_cookie_has_secure_host_only_attributes()
    {
        var cookie = new CookieBuilder();
        ProductionSecurity.ConfigureHostCookie(cookie, "Session");
        Assert.Equal("__Host-Raqam-Session", cookie.Name);
        Assert.Equal("/", cookie.Path);
        Assert.Null(cookie.Domain);
        Assert.True(cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
    }

    [Theory]
    [InlineData("http", null, null, 400, false)]
    [InlineData("https", "https://other.example.test", null, 403, false)]
    [InlineData("https", null, "cross-site", 403, false)]
    [InlineData("https", Origin, "same-origin", 200, true)]
    [InlineData("https", null, null, 200, true)]
    public async Task Production_rejects_http_and_foreign_browser_writes(string scheme, string? origin, string? fetchSite, int expected, bool reachesEndpoint)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/auth/login";
        if (origin is not null) context.Request.Headers.Origin = origin;
        if (fetchSite is not null) context.Request.Headers["Sec-Fetch-Site"] = fetchSite;
        var called = false;
        var middleware = new ResponseSecurityMiddleware(_ => { called = true; return Task.CompletedTask; }, new ProductionSecurity(Origin, []));
        await middleware.InvokeAsync(context);
        Assert.Equal(expected, context.Response.StatusCode);
        Assert.Equal(reachesEndpoint, called);
    }

    [Fact]
    public async Task Private_responses_get_security_headers_without_production_configuration()
    {
        using var host = await new HostBuilder().ConfigureWebHost(web =>
        {
            web.UseTestServer();
            web.Configure(app =>
            {
                app.UseMiddleware<ResponseSecurityMiddleware>();
                app.Run(context => context.Response.WriteAsync("test"));
            });
        }).StartAsync();
        using var client = host.GetTestClient();
        using var response = await client.GetAsync("/api/v1/test");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public void Database_repository_rejects_unencrypted_key_before_accessing_storage()
    {
        var repository = new DatabaseKeyRepository(null!);
        Assert.Throws<InvalidOperationException>(() => repository.StoreElement(
            XElement.Parse("<key id='test'><descriptor><masterKey>secret</masterKey></descriptor></key>"), "test"));
    }

    [Fact]
    public void Production_refuses_default_key_storage()
    {
        var config = new ConfigurationBuilder().Build();
        Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(), config, true));
    }

    [Fact]
    public void Production_refuses_database_key_storage_without_certificate()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DataProtection:Storage"] = "Database",
            ["DataProtection:ApplicationName"] = "Raqam-Tests"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(), config, true));
    }

    [Fact]
    public void Malformed_certificate_base64_reports_safe_diagnostic()
    {
        var settings = CertificateSettings();
        settings["DataProtection:CertificateBase64"] = "not-base64!";
        var error = Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), true));
        Assert.Contains("Base64 is malformed", error.Message);
        Assert.DoesNotContain("not-base64!", error.ToString());
        Assert.DoesNotContain("test-only-password", error.ToString());
        Assert.Null(error.InnerException);
    }

    [Fact]
    public void Invalid_pfx_reports_safe_import_diagnostic_with_decoded_length()
    {
        var settings = CertificateSettings();
        var encoded = Convert.ToBase64String("not a pkcs12"u8.ToArray());
        settings["DataProtection:CertificateBase64"] = encoded;
        var error = Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), true));
        Assert.Contains("PFX import failed", error.Message);
        Assert.Contains("12 decoded bytes", error.Message);
        Assert.DoesNotContain(encoded, error.ToString());
        Assert.DoesNotContain("test-only-password", error.ToString());
        Assert.Null(error.InnerException);
    }

    [Theory]
    [InlineData("1", "YWJj")]
    [InlineData("0", "")]
    [InlineData("invalid", "YWJj")]
    [InlineData("0:1", "YWJj")]
    public void Invalid_certificate_part_indices_or_content_are_refused(string index, string value)
    {
        var settings = CertificateSettings();
        settings[$"DataProtection:CertificateBase64Parts:{index}"] = value;
        var error = Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), true));
        Assert.Contains("consecutively numbered from zero", error.Message);
    }

    [Theory]
    [InlineData("DataProtection:CertificateBase64")]
    [InlineData("DataProtection:CertificatePath")]
    public void Certificate_parts_cannot_be_combined_with_another_source(string other)
    {
        var settings = CertificateSettings();
        settings["DataProtection:CertificateBase64Parts:0"] = "YWJj";
        settings[other] = "another-source";
        var error = Assert.Throws<InvalidOperationException>(() => KeyProtection.Configure(new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), true));
        Assert.Contains("one certificate source", error.Message);
    }

    private static Dictionary<string, string?> CertificateSettings() => new()
    {
        ["DataProtection:Storage"] = "Database",
        ["DataProtection:ApplicationName"] = "Raqam-Tests",
        ["DataProtection:CertificatePassword"] = "test-only-password"
    };

    [Theory]
    [InlineData(true, false, X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet)]
    [InlineData(false, true, X509KeyStorageFlags.DefaultKeySet)]
    [InlineData(false, false, X509KeyStorageFlags.EphemeralKeySet)]
    public void Certificate_storage_flags_match_host_without_persisting_windows_keys(bool isWindows, bool isMacOS, X509KeyStorageFlags expected)
    {
        var flags = KeyProtection.CertificateStorageFlags(isWindows, isMacOS);
        Assert.Equal(expected, flags);
        Assert.False(flags.HasFlag(X509KeyStorageFlags.PersistKeySet));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Certificate_protected_keys_survive_service_provider_restart(bool useParts)
    {
        // Isolated XML storage: use the actual framework protection and the production
        // certificate configuration, but never pollute the real dev database's key ring.
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=Raqam security test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(7));
        const string password = "test-only-password";
        var settings = CertificateSettings();
        var encoded = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, password));
        if (useParts)
        {
            var parts = encoded.Chunk(1200).ToArray();
            for (var i = 0; i < parts.Length; i++)
                settings[$"DataProtection:CertificateBase64Parts:{i}"] = new string(parts[i]);
        }
        else settings["DataProtection:CertificateBase64"] = encoded;
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var xml = new MemoryXmlRepository();

        ServiceProvider CreateServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            KeyProtection.Configure(services, config, true);
            // Override with a non-database test store after the production configuration.
            services.Configure<KeyManagementOptions>(options => options.XmlRepository = xml);
            return services.BuildServiceProvider();
        }

        string encrypted;
        using (var first = CreateServices())
            encrypted = first.GetRequiredService<IDataProtectionProvider>().CreateProtector("test").Protect("example");
        Assert.NotEmpty(xml.Elements);
        Assert.All(xml.Elements.Where(element => element.Name.LocalName == "key"), element =>
            Assert.Contains(element.Descendants(), node => node.Name.LocalName == "encryptedSecret"));
        using var restarted = CreateServices();
        Assert.Equal("example", restarted.GetRequiredService<IDataProtectionProvider>().CreateProtector("test").Unprotect(encrypted));
    }

    private sealed class MemoryXmlRepository : IXmlRepository
    {
        public List<XElement> Elements { get; } = [];
        public IReadOnlyCollection<XElement> GetAllElements() => Elements.Select(element => new XElement(element)).ToArray();
        public void StoreElement(XElement element, string friendlyName) => Elements.Add(new XElement(element));
    }
}

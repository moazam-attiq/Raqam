using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

namespace Raqam.Api.Security;

/// <summary>Fail closed when hosted; development keeps the existing local workflow.
/// Same-origin delivery is the default, so no purchased domain or third-party cookies are needed.</summary>
internal sealed record ProductionSecurity(string PublicOrigin, IReadOnlyList<IPAddress> TrustedProxies)
{
    public static ProductionSecurity Read(IConfiguration config)
    {
        if (!TryHttpsOrigin(config["Hosting:PublicOrigin"], out var origin))
            throw new InvalidOperationException("Production requires Hosting:PublicOrigin to be an exact HTTPS origin.");
        var hosts = (config["AllowedHosts"] ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (hosts.Length == 0 || hosts.Any(h => Uri.CheckHostName(h) != UriHostNameType.Dns || h.Contains('*'))
            || !hosts.Contains(origin!.IdnHost, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Production requires exact AllowedHosts including the public hostname; wildcards are not allowed.");
        if ((config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []).Length != 0)
            throw new InvalidOperationException("Production uses same-origin hosting. Cors:AllowedOrigins must be empty.");

        try
        {
            var connection = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Default"));
            if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.Database)
                || string.IsNullOrWhiteSpace(connection.Username) || string.IsNullOrWhiteSpace(connection.Password)
                || connection.SslMode != SslMode.VerifyFull)
                throw new InvalidOperationException();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            // No connection string or password should appear in startup diagnostics.
            throw new InvalidOperationException("Production requires a PostgreSQL connection with credentials and SSL Mode=VerifyFull.");
        }

        var proxies = new List<IPAddress>();
        foreach (var configured in config.GetSection("Hosting:TrustedProxies").Get<string[]>() ?? [])
        {
            if (!IPAddress.TryParse(configured, out var address) || address.Equals(IPAddress.Any)
                || address.Equals(IPAddress.IPv6Any))
                throw new InvalidOperationException("Hosting:TrustedProxies must contain exact, non-wildcard IP addresses.");
            proxies.Add(address);
        }
        return new(origin!.GetLeftPart(UriPartial.Authority), proxies);
    }

    internal static bool TryHttpsOrigin(string? value, out Uri? origin) =>
        Uri.TryCreate(value, UriKind.Absolute, out origin) && origin.Scheme == Uri.UriSchemeHttps
        && origin.HostNameType == UriHostNameType.Dns && origin.UserInfo.Length == 0
        && origin.AbsolutePath == "/" && origin.Query.Length == 0 && origin.Fragment.Length == 0
        && string.Equals(value, origin.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);

    public static void ValidateRuntime()
    {
        // The package patch alone does not update the server's shared frameworks.
        var minimum = new Version(10, 0, 16);
        var asp = typeof(WebApplication).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion.Split('+')[0].Split('-')[0];
        if (Environment.Version.Major != 10 || Environment.Version < minimum
            || !Version.TryParse(asp, out var aspVersion) || aspVersion.Major != 10 || aspVersion < minimum)
            throw new InvalidOperationException("Production requires supported patched .NET and ASP.NET Core 10 runtimes (10.0.16 or later .NET 10 patch).");
    }

    public void ConfigureProxy(IServiceCollection services)
    {
        if (TrustedProxies.Count == 0) return;
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var proxy in TrustedProxies) options.KnownProxies.Add(proxy);
        });
    }

    internal bool AllowsOrigin(string origin) => string.Equals(PublicOrigin, origin, StringComparison.OrdinalIgnoreCase);

    public static void ConfigureHostCookie(CookieBuilder cookie, string name)
    {
        cookie.Name = "__Host-Raqam-" + name;
        cookie.Path = "/";
        cookie.Domain = null;
        cookie.HttpOnly = true;
        cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.SameSite = SameSiteMode.Lax;
    }
}

using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Raqam.Infrastructure.Persistence.Security;

namespace Raqam.Api.Security;

internal static class KeyProtection
{
    public static void Configure(IServiceCollection services, IConfiguration config, bool production)
    {
        var applicationName = config["DataProtection:ApplicationName"];
        var file = config["DataProtection:CertificatePath"];
        var encoded = config["DataProtection:CertificateBase64"];
        var parts = ReadCertificateParts(config);
        var directory = config["DataProtection:KeysPath"];
        var storage = config["DataProtection:Storage"] ?? (string.IsNullOrWhiteSpace(directory) ? "Default" : "FileSystem");
        var hasFile = !string.IsNullOrWhiteSpace(file);
        var hasEncoded = !string.IsNullOrWhiteSpace(encoded);
        var sourceCount = (hasFile ? 1 : 0) + (hasEncoded ? 1 : 0) + (parts is not null ? 1 : 0);

        if (production && (storage != "Database" || string.IsNullOrWhiteSpace(applicationName)))
            throw new InvalidOperationException("Production requires database-backed Data Protection and a distinct application name.");

        var builder = services.AddDataProtection().SetApplicationName(applicationName ?? "Raqam");
        if (storage == "Default" && !production && sourceCount == 0) return;

        if (storage is not ("Database" or "FileSystem") || sourceCount != 1)
            throw new InvalidOperationException("Persistent Data Protection requires one certificate source and Database or FileSystem storage.");

        var certificate = LoadCertificate(hasFile ? file : null, parts ?? encoded, config["DataProtection:CertificatePassword"]);

        builder.ProtectKeysWithCertificate(certificate);
        if (storage == "Database")
        {
            services.AddSingleton<DatabaseKeyRepository>();
            services.AddOptions<KeyManagementOptions>().Configure<DatabaseKeyRepository>((options, repository) =>
                options.XmlRepository = repository);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException("FileSystem Data Protection requires KeysPath.");
            builder.PersistKeysToFileSystem(new DirectoryInfo(directory));
        }
    }

    private static string? ReadCertificateParts(IConfiguration config)
    {
        // Some shared hosting panels limit the length of each environment variable.
        // Accept the same PFX as consecutive Base64 parts, never a second certificate.
        var section = config.GetSection("DataProtection:CertificateBase64Parts");
        var children = section.GetChildren().ToArray();
        if (!string.IsNullOrWhiteSpace(section.Value))
            throw new InvalidOperationException("Data Protection certificate parts must be numbered from zero.");
        if (children.Length == 0) return null;
        var joined = new StringBuilder();
        for (var i = 0; i < children.Length; i++)
        {
            var part = children[i];
            if (part.Key != i.ToString(CultureInfo.InvariantCulture) || string.IsNullOrWhiteSpace(part.Value) || part.GetChildren().Any())
                throw new InvalidOperationException("Data Protection certificate parts must be nonempty and consecutively numbered from zero.");
            joined.Append(part.Value);
        }
        return joined.ToString();
    }

    private static X509Certificate2 LoadCertificate(string? file, string? encoded, string? password)
    {
        byte[]? pfx = null;
        X509Certificate2 certificate;
        try
        {
            if (file is null)
                pfx = Convert.FromBase64String(encoded!);
            // Windows shared IIS hosting does not necessarily load a user profile.
            // Select machine context as recommended by MonsterASP.NET, while keeping
            // the private key ephemeral: no persisted machine-store key is created.
            // macOS needs its temporary keychain; Linux uses in-memory keys.
            var flags = CertificateStorageFlags(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS());
            certificate = file is not null
                ? X509CertificateLoader.LoadPkcs12FromFile(file, password, flags)
                : X509CertificateLoader.LoadPkcs12(pfx!, password, flags);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Data Protection certificate Base64 is malformed. Check for a truncated or incorrectly copied value.");
        }
        catch (CryptographicException ex)
        {
            // HRESULT, exception type and byte count help troubleshoot hosting imports
            // without echoing a potentially sensitive native error message or path.
            var size = pfx is null ? "file source" : $"{pfx.Length} decoded bytes";
            throw new InvalidOperationException($"Data Protection PFX import failed ({ex.GetType().Name}, HRESULT 0x{ex.HResult:X8}, {size}). Check the PFX export password, full certificate value and host compatibility.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or PlatformNotSupportedException)
        {
            throw new InvalidOperationException($"Data Protection certificate import failed ({ex.GetType().Name}). Check the configured certificate source and host support.");
        }
        finally
        {
            if (pfx is not null) CryptographicOperations.ZeroMemory(pfx);
        }

        try
        {
            if (!certificate.HasPrivateKey)
                throw new InvalidOperationException("Data Protection certificate does not contain a private key.");
            using var rsa = certificate.GetRSAPublicKey();
            if (rsa is null || rsa.KeySize < 2048)
                throw new InvalidOperationException("Data Protection requires an RSA certificate with a key size of at least 2048 bits.");
            using var privateKey = certificate.GetRSAPrivateKey();
            if (privateKey is null)
                throw new InvalidOperationException("Data Protection certificate has no accessible RSA private key.");
            var now = DateTime.UtcNow;
            if (now < certificate.NotBefore.ToUniversalTime() || now >= certificate.NotAfter.ToUniversalTime())
                throw new InvalidOperationException("Data Protection certificate is not yet valid or has expired. Check the host clock and certificate validity dates.");
            return certificate;
        }
        catch (CryptographicException ex)
        {
            certificate.Dispose();
            throw new InvalidOperationException($"Data Protection cannot access the RSA certificate key ({ex.GetType().Name}, HRESULT 0x{ex.HResult:X8}).");
        }
        catch
        {
            certificate.Dispose();
            throw;
        }
    }

    internal static X509KeyStorageFlags CertificateStorageFlags(bool isWindows, bool isMacOS) =>
        isWindows ? X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet
        : isMacOS ? X509KeyStorageFlags.DefaultKeySet : X509KeyStorageFlags.EphemeralKeySet;

    public static void Verify(IServiceProvider services)
    {
        // A replacement certificate must not silently strand old subscriptions or
        // sessions. Confirm all existing unrevoked keys can be opened first.
        var keyManager = services.GetRequiredService<IKeyManager>();
        foreach (var key in keyManager.GetAllKeys().Where(key => !key.IsRevoked))
        {
            if (key.CreateEncryptor() is null)
                throw new InvalidOperationException("An existing Data Protection key cannot be decrypted.");
        }
        var protector = services.GetRequiredService<IDataProtectionProvider>().CreateProtector("Raqam.ProductionStartup.v1");
        const string check = "key-ring-ready";
        if (protector.Unprotect(protector.Protect(check)) != check
            || services.GetRequiredService<DatabaseKeyRepository>().GetAllElements().Count == 0)
            throw new InvalidOperationException("Persistent Data Protection self-check failed.");
    }
}

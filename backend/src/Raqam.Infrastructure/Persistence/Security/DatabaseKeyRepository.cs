using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Raqam.Infrastructure.Persistence.Security;

/// <summary>Persists the framework's encrypted key XML in the existing PostgreSQL database
/// rather than needing a paid durable disk. The framework alone performs key encryption.
/// Key retrieval/storage failures propagate; no fallback to transient keys.</summary>
public sealed class DatabaseKeyRepository(IServiceScopeFactory scopes) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RaqamDbContext>();
        return db.DataProtectionKeys.AsNoTracking().OrderBy(key => key.Id)
            .Select(key => key.Xml).ToList().Select(Parse).ToArray();
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);
        // Certificate protection is mandatory for key records stored in PostgreSQL.
        // Revocation records are metadata, not encryption key material.
        RequireProtectedKey(element);
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RaqamDbContext>();
        db.DataProtectionKeys.Add(new DataProtectionKeyRecord
        {
            FriendlyName = friendlyName,
            Xml = element.ToString(SaveOptions.DisableFormatting)
        });
        db.SaveChanges();
    }

    internal static XElement Parse(string xml)
    {
        using var input = new StringReader(xml);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 1_000_000
        });
        var element = XElement.Load(reader, LoadOptions.None);
        RequireProtectedKey(element);
        return element;
    }

    private static void RequireProtectedKey(XElement element)
    {
        if (element.Name.LocalName == "key"
            && !element.Descendants().Any(node => node.Name.LocalName == "encryptedSecret"))
            throw new InvalidOperationException("Refusing to use an unencrypted Data Protection key.");
    }
}

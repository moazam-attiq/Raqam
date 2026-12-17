using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class AccountImportMappingTests
{
    private static readonly SavedMapping Saved =
        new(1, "Date", "d/M/yyyy", "Details", null, AmountLayout.Signed, "Amount", null, null, false, '.');

    [Fact]
    public void A_new_mapping_belongs_to_the_owners_account_and_keeps_its_settings()
    {
        var userId = TestData.NewUserId();
        var accountId = Guid.NewGuid();

        var mapping = AccountImportMapping.Create(userId, accountId, Saved, TestData.Now);

        Assert.NotEqual(Guid.Empty, mapping.Id);
        Assert.Equal(userId, mapping.UserId);
        Assert.Equal(accountId, mapping.AccountId);
        Assert.Equal(Saved, mapping.GetMapping());
        Assert.Equal(TestData.Now, mapping.UpdatedAtUtc);
    }

    [Fact]
    public void Replacing_swaps_the_settings_and_the_time()
    {
        var mapping = AccountImportMapping.Create(TestData.NewUserId(), Guid.NewGuid(), Saved, TestData.Now);
        var changed = Saved with { InvertSign = true, DecimalSeparator = ',' };

        mapping.Replace(changed, TestData.Later);

        Assert.Equal(changed, mapping.GetMapping());
        Assert.Equal(TestData.Later, mapping.UpdatedAtUtc);
    }

    [Fact]
    public void An_owner_and_account_are_required()
    {
        Assert.Throws<DomainException>(() => AccountImportMapping.Create(Guid.Empty, Guid.NewGuid(), Saved, TestData.Now));
        Assert.Throws<DomainException>(() => AccountImportMapping.Create(TestData.NewUserId(), Guid.Empty, Saved, TestData.Now));
    }
}

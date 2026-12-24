using Nelsar.Axia.Infrastructure.Identity;

namespace Nelsar.Axia.Tests;

public class AccountControlFlagsTests
{
    [Fact]
    public void Lock_SetsAccountDisable_AndLeavesOtherBits()
    {
        var flags = AccountControlFlags.WithDisabled(AccountControlFlags.NormalAccount, disabled: true);

        Assert.Equal(AccountControlFlags.NormalAccount | AccountControlFlags.AccountDisabled, flags);
        Assert.True(AccountControlFlags.IsDisabled(flags));
    }

    [Fact]
    public void Unlock_ClearsAccountDisable_AndLeavesPasswordNeverExpires()
    {
        var locked = AccountControlFlags.NormalAccount
                     | AccountControlFlags.AccountDisabled
                     | AccountControlFlags.PasswordNeverExpires;

        var unlocked = AccountControlFlags.WithDisabled(locked, disabled: false);

        Assert.False(AccountControlFlags.IsDisabled(unlocked));
        Assert.True(AccountControlFlags.NeverExpires(unlocked));
    }

    [Fact]
    public void PasswordNeverExpires_TogglesOnlyItsOwnBit()
    {
        var set = AccountControlFlags.WithPasswordNeverExpires(AccountControlFlags.NormalAccount, neverExpires: true);
        var cleared = AccountControlFlags.WithPasswordNeverExpires(set, neverExpires: false);

        Assert.True(AccountControlFlags.NeverExpires(set));
        Assert.False(AccountControlFlags.NeverExpires(cleared));
        Assert.Equal(AccountControlFlags.NormalAccount, cleared);
    }
}

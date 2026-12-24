using System.Globalization;
using Novell.Directory.Ldap;

namespace Nelsar.Axia.Infrastructure.Identity;

/// <summary>
/// Active Directory <c>userAccountControl</c> bits this fork reads and writes on user accounts.
/// Isolated here so provider patches stay small when merging upstream.
/// </summary>
internal static class AccountControlFlags
{
    /// <summary>ACCOUNTDISABLE — bit 0x2.</summary>
    public const int AccountDisabled = 0x2;

    /// <summary>NORMAL_ACCOUNT — bit 0x200. Default when the attribute is first written.</summary>
    public const int NormalAccount = 0x200;

    /// <summary>DONT_EXPIRE_PASSWD — bit 0x10000. "Password never expires".</summary>
    public const int PasswordNeverExpires = 0x10000;

    /// <summary>
    /// Auxiliary class used on OpenLDAP <c>inetOrgPerson</c> entries that are not AD <c>user</c>
    /// objects. Active Directory already allows <c>userAccountControl</c> on <c>user</c>.
    /// </summary>
    public const string AuxiliaryObjectClass = "axiaAccountFlags";

    public static bool TryRead(LdapAttributeSet attrs, out int flags)
    {
        flags = 0;
        if (!attrs.TryGetValue("userAccountControl", out var attr))
            return false;

        return int.TryParse(attr.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out flags);
    }

    public static bool IsDisabled(int flags) => (flags & AccountDisabled) != 0;

    public static bool NeverExpires(int flags) => (flags & PasswordNeverExpires) != 0;

    public static int WithDisabled(int flags, bool disabled) =>
        disabled ? flags | AccountDisabled : flags & ~AccountDisabled;

    public static int WithPasswordNeverExpires(int flags, bool neverExpires) =>
        neverExpires ? flags | PasswordNeverExpires : flags & ~PasswordNeverExpires;

    public static string Format(int flags) => flags.ToString(CultureInfo.InvariantCulture);
}

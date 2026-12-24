using System.ComponentModel.DataAnnotations;

namespace Nelsar.Axia.Contracts.Requests;

public class UserUpdateRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    public string? Password { get; set; }

    /// <summary>
    /// When set, locks or unlocks the account. Omitted or null leaves the current state.
    /// </summary>
    public bool? Locked { get; set; }

    /// <summary>
    /// When set, turns Active Directory "password never expires" on or off. Omitted or null
    /// leaves the current state.
    /// </summary>
    public bool? PasswordNeverExpires { get; set; }

    /// <summary>
    /// The aliases that should deliver to this account's mailbox after the save. Omitted or
    /// null leaves Mailcow aliases unchanged. An empty array removes every alias Axia manages
    /// for this mailbox.
    /// </summary>
    public string[]? Aliases { get; set; }
}

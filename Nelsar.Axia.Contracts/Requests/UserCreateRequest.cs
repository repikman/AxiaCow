using System.ComponentModel.DataAnnotations;

namespace Nelsar.Axia.Contracts.Requests;

public class UserCreateRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// When true, after the directory write Axia asks Mailcow to sync with LDAP and waits
    /// until the mailbox appears. Omitted or false leaves Mailcow to its periodic sync.
    /// </summary>
    public bool SyncMailcow { get; set; }
}

namespace Nelsar.Axia.Contracts.Common;

/// <summary>
/// Whether a create can ask Mailcow to sync with LDAP right now.
/// </summary>
public record MailcowSyncAvailabilityDto(bool Available, string? Message);

namespace Nelsar.Axia.Contracts.Common;

/// <summary>
/// Aliases Mailcow currently delivers to this account's mailbox. <see cref="Available"/> is
/// false when the connection is off, the account has no mail, or Mailcow could not be read.
/// </summary>
public record UserMailcowAliasesDto(
    bool Available,
    string? Mailbox,
    string[] Aliases,
    string? Message);

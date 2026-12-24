namespace Nelsar.Axia.Contracts.Common;

/// <summary>
/// Mailcow connection settings as the console may see them. The API key is never included:
/// <see cref="ApiKeySet"/> only says whether one is stored.
/// </summary>
public record MailcowSettingsDto(
    string BaseUrl,
    bool ApiKeySet,
    bool SkipTlsVerify,
    int TimeoutSeconds,
    bool Enabled);

namespace Nelsar.Axia.Application.Interfaces;

/// <summary>Talks to Mailcow's HTTP API. The key is passed in; this port does not read settings.</summary>
public interface IMailcowClient
{
    Task<MailcowProbeResult> ProbeAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MailcowAlias>> ListAliasesAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);

    Task AddAliasAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string address,
        string gotoMailbox,
        CancellationToken cancellationToken = default);

    Task DeleteAliasesAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken = default);

    /// <summary>Queues an identity-provider sync. Mailcow starts it within a minute.</summary>
    Task RequestIdentitySyncAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);

    Task<bool> MailboxExistsAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string address,
        CancellationToken cancellationToken = default);
}

public sealed record MailcowProbeResult(bool Success, int? StatusCode, string Message);

public sealed record MailcowAlias(string Id, string Address, string Goto, bool Active);

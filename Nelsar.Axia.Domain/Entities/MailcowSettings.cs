using Nelsar.Axia.Domain.Common;
using Nelsar.Axia.Domain.Exceptions;
using Nelsar.Axia.Domain.Resources;
using Nelsar.Axia.Domain.ValueObjects;

namespace Nelsar.Axia.Domain.Entities;

/// <summary>
/// How this instance reaches the Mailcow API. One row: there is one Mailcow to talk to.
/// The API key is stored encrypted and never belongs on a DTO.
/// </summary>
public class MailcowSettings
{
    public static readonly Guid SingletonId = Guid.Parse("8f3c2a10-6b4e-4d91-9c7a-1e5b0d8a4f21");

    public const int MaximumBaseUrlLength = 512;
    public const int MaximumApiKeyLength = 256;
    public const int DefaultTimeoutSeconds = 15;
    public const int MinimumTimeoutSeconds = 5;
    public const int MaximumTimeoutSeconds = 120;

    /// <summary>For EF materialisation only.</summary>
    private MailcowSettings()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Origin of the Mailcow HTTPS endpoint, without a trailing slash. Empty until configured.</summary>
    public string BaseUrl { get; private set; } = string.Empty;

    public EncryptedSecret EncryptedApiKey { get; private set; } = EncryptedSecret.None;

    /// <summary>
    /// Accept a certificate the host does not trust, or whose name does not match. Needed for a
    /// stand with a self-signed certificate; leave off against a public Mailcow.
    /// </summary>
    public bool SkipTlsVerify { get; private set; }

    public int TimeoutSeconds { get; private set; } = DefaultTimeoutSeconds;

    public bool Enabled { get; private set; }

    public static MailcowSettings CreateEmpty() => new()
    {
        Id = SingletonId,
        TimeoutSeconds = DefaultTimeoutSeconds,
    };

    /// <summary>
    /// Replaces the connection. An empty <paramref name="baseUrl"/> is allowed while the
    /// connection is off, so an administrator can save a draft.
    /// </summary>
    public void Replace(
        string? baseUrl,
        EncryptedSecret apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        bool enabled)
    {
        var url = NormalizeBaseUrl(baseUrl);

        if (timeoutSeconds < MinimumTimeoutSeconds || timeoutSeconds > MaximumTimeoutSeconds)
            throw new DomainValidationException(
                DomainMessages.MailcowTimeoutOutOfRange(timeoutSeconds, MinimumTimeoutSeconds, MaximumTimeoutSeconds));

        if (enabled)
        {
            if (url.Length == 0)
                throw new DomainValidationException(DomainMessages.MailcowBaseUrlRequired());

            if (apiKey.IsEmpty)
                throw new DomainValidationException(DomainMessages.MailcowApiKeyRequired());
        }

        BaseUrl = url;
        EncryptedApiKey = apiKey;
        SkipTlsVerify = skipTlsVerify;
        TimeoutSeconds = timeoutSeconds;
        Enabled = enabled;
    }

    /// <summary>
    /// An absolute http or https URL, without credentials in the address: the key belongs in
    /// its own field, not in the URL a log or a screenshot might show.
    /// </summary>
    public static string NormalizeBaseUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            return string.Empty;

        var trimmed = DomainGuard.RequiredText(baseUrl, nameof(BaseUrl), MaximumBaseUrlLength)
            .TrimEnd('/');

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || string.IsNullOrEmpty(uri.Host))
        {
            throw new DomainValidationException(DomainMessages.MailcowBaseUrlInvalid());
        }

        return trimmed;
    }
}

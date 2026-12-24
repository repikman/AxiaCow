using System.ComponentModel.DataAnnotations;

namespace Nelsar.Axia.Contracts.Requests;

public class MailcowSettingsUpdateRequest
{
    /// <summary>Origin of Mailcow, for example https://mail.example.com. Empty is allowed while the connection is off.</summary>
    [MaxLength(512)]
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Read-write API key. Null or empty keeps the stored key, the same way a provider bind
    /// password is kept when the field is left blank.
    /// </summary>
    [MaxLength(256)]
    public string? ApiKey { get; set; }

    public bool SkipTlsVerify { get; set; }

    [Range(5, 120)]
    public int TimeoutSeconds { get; set; } = 15;

    public bool Enabled { get; set; }
}

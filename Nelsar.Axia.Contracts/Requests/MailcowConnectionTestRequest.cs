using System.ComponentModel.DataAnnotations;

namespace Nelsar.Axia.Contracts.Requests;

/// <summary>
/// Optional overrides for a probe. Omitted fields use the stored settings, so an administrator
/// can test a new address before saving it, or retest the saved connection.
/// </summary>
public class MailcowConnectionTestRequest
{
    [MaxLength(512)]
    public string? BaseUrl { get; set; }

    [MaxLength(256)]
    public string? ApiKey { get; set; }

    public bool? SkipTlsVerify { get; set; }

    [Range(5, 120)]
    public int? TimeoutSeconds { get; set; }
}

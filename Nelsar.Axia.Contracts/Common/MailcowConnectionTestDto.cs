namespace Nelsar.Axia.Contracts.Common;

/// <summary>Outcome of a Mailcow API probe. A failed probe is still a 200: the settings page shows the reason.</summary>
public record MailcowConnectionTestDto(
    bool Success,
    int? StatusCode,
    string Message);

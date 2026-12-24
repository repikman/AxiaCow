using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Contracts.Requests;

namespace Nelsar.Axia.Contracts.Modules;

/// <summary>Mailcow API connection, stored in this application's database.</summary>
public interface IMailcowSettingsModule : IOpencoreModule
{
    Task<MailcowSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<MailcowSettingsDto> UpdateAsync(
        MailcowSettingsUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<MailcowConnectionTestDto> TestAsync(
        MailcowConnectionTestRequest request,
        CancellationToken cancellationToken = default);
}

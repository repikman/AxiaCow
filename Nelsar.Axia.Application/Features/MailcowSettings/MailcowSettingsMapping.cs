using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Entities;

namespace Nelsar.Axia.Application.Features.Mailcow;

internal static class MailcowSettingsMapping
{
    public static MailcowSettingsDto ToDto(MailcowSettings settings) =>
        new(
            settings.BaseUrl,
            !settings.EncryptedApiKey.IsEmpty,
            settings.SkipTlsVerify,
            settings.TimeoutSeconds,
            settings.Enabled);

    public static MailcowSettingsDto Empty() =>
        ToDto(MailcowSettings.CreateEmpty());
}

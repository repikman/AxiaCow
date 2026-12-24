using Nelsar.Axia.Domain.Entities;

namespace Nelsar.Axia.Domain.Repositories;

public interface IMailcowSettingsRepository
{
    Task<MailcowSettings?> GetAsync(CancellationToken cancellationToken = default);

    Task<MailcowSettings> SaveAsync(MailcowSettings settings, CancellationToken cancellationToken = default);
}

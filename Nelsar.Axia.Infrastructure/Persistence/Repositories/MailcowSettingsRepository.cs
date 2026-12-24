using Microsoft.EntityFrameworkCore;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Repositories;

namespace Nelsar.Axia.Infrastructure.Persistence.Repositories;

internal class MailcowSettingsRepository : IMailcowSettingsRepository
{
    private readonly IAppDbContext _db;

    public MailcowSettingsRepository(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<MailcowSettings?> GetAsync(CancellationToken cancellationToken = default) =>
        await _db.MailcowSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == MailcowSettings.SingletonId, cancellationToken);

    public async Task<MailcowSettings> SaveAsync(MailcowSettings settings, CancellationToken cancellationToken = default)
    {
        var existing = await _db.MailcowSettings
            .FirstOrDefaultAsync(x => x.Id == MailcowSettings.SingletonId, cancellationToken);

        if (existing is null)
        {
            _db.MailcowSettings.Add(settings);
            await _db.SaveChangesAsync(cancellationToken);
            return settings;
        }

        existing.Replace(
            settings.BaseUrl,
            settings.EncryptedApiKey,
            settings.SkipTlsVerify,
            settings.TimeoutSeconds,
            settings.Enabled);

        await _db.SaveChangesAsync(cancellationToken);
        return existing;
    }
}

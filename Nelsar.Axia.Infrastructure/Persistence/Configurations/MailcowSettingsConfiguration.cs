using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.ValueObjects;

namespace Nelsar.Axia.Infrastructure.Persistence.Configurations;

internal sealed class MailcowSettingsConfiguration : IEntityTypeConfiguration<MailcowSettings>
{
    public void Configure(EntityTypeBuilder<MailcowSettings> entity)
    {
        entity.ToTable("MailcowSettings");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.BaseUrl).IsRequired().HasMaxLength(MailcowSettings.MaximumBaseUrlLength)
            .HasDefaultValue(string.Empty);
        entity.Property(x => x.EncryptedApiKey).IsRequired().HasMaxLength(2048)
            .HasDefaultValue(EncryptedSecret.None);
        entity.Property(x => x.SkipTlsVerify).IsRequired();
        entity.Property(x => x.TimeoutSeconds).IsRequired();
        entity.Property(x => x.Enabled).IsRequired();
    }
}

using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Services;

public sealed class SiteSettingsProvider(LocalPartyDbContext db)
{
    public async Task<SiteSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        return await db.SiteSettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            ?? new SiteSettings();
    }
}

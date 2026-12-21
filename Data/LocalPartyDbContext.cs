using GreensLocalPartyWebsite.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace GreensLocalPartyWebsite.Data;
public sealed class LocalPartyDbContext(DbContextOptions<LocalPartyDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<EventItem> Events => Set<EventItem>();
    public DbSet<NewsItem> News => Set<NewsItem>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();
}

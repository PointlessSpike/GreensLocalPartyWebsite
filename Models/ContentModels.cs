using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
namespace GreensLocalPartyWebsite.Models;
public sealed class ApplicationUser : IdentityUser { }
public sealed record HomePageModel(IReadOnlyList<EventItem> Events, IReadOnlyList<NewsItem> News);
public sealed class EventItem { public int Id { get; set; } [Required, MaxLength(160)] public string Title { get; set; } = ""; [Required] public DateTime StartsAt { get; set; } public string? Location { get; set; } public string? Description { get; set; } }
public sealed class NewsItem { public int Id { get; set; } [Required, MaxLength(160)] public string Title { get; set; } = ""; [Required] public string Body { get; set; } = ""; public DateTime PublishedAt { get; set; } = DateTime.UtcNow; }
public sealed class ContactMessage { public int Id { get; set; } [Required, MaxLength(120)] public string Name { get; set; } = ""; [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = ""; [Required, MaxLength(200)] public string Subject { get; set; } = ""; [Required, MaxLength(5000)] public string Message { get; set; } = ""; public DateTime ReceivedAt { get; set; } = DateTime.UtcNow; }
public sealed class ContactForm { [Required, MaxLength(120)] public string Name { get; set; } = ""; [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = ""; [Required, MaxLength(200)] public string Subject { get; set; } = ""; [Required, MaxLength(5000)] public string Message { get; set; } = ""; }
public sealed class SiteSettings
{
    public int Id { get; set; }
    [Required, MaxLength(160)] public string PartyName { get; set; } = "Local Green Party";
    [MaxLength(80)] public string ShortName { get; set; } = "Green Party";
    [MaxLength(255)] public string? LogoPath { get; set; }
    [MaxLength(255)] public string? FaviconPath { get; set; }
    [MaxLength(20)] public string PrimaryColour { get; set; } = "#16804b";
    [MaxLength(20)] public string SecondaryColour { get; set; } = "#0d5030";
    [MaxLength(254)] public string? ContactEmail { get; set; }
    [MaxLength(1000)] public string? ContactAddress { get; set; }
    [MaxLength(500)] public string WebsiteDescription { get; set; } = "A local Green Party organisation working for a fairer, healthier and more sustainable community.";
    [MaxLength(2000)] public string? SocialLinks { get; set; }
    public bool IsConfigured { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public sealed class SiteContent
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Key { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string BodyHtml { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

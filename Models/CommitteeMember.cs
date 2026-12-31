using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using GreensLocalPartyWebsite.Areas.Identity.Data;

namespace GreensLocalPartyWebsite.Models;

public class CommitteeMember
{
    public int ID { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>Newline-separated list of roles.</summary>
    [Required]
    public string Roles { get; set; } = string.Empty;

    [Display(Name = "Photo")]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Sort Order")]
    public int SortOrder { get; set; } = 0;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Linked member account")]
    public string? UserId { get; set; }

    public GreensLocalPartyWebsiteUser? LinkedUser { get; set; }

    [NotMapped]
    public IFormFile? PhotoFile { get; set; }

    [NotMapped]
    public IEnumerable<string> RoleList =>
        Roles.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

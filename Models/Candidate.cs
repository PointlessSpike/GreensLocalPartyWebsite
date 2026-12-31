using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GreensLocalPartyWebsite.Models;

public class Candidate
{
    public const int DefaultElectionYear = 2027;

    public int ID { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Ward { get; set; }

    [Display(Name = "Parliamentary constituency")]
    public string? Constituency { get; set; }

    [Display(Name = "Election Year")]
    public int ElectionYear { get; set; } = DefaultElectionYear;

    [Display(Name = "Election")]
    public int? ElectionId { get; set; }
    public Election? Election { get; set; }

    public string? Bio { get; set; }

    [Display(Name = "Campaign Priorities")]
    public string? CampaignPriorities { get; set; }

    [Display(Name = "Why do you want to be a candidate?")]
    public string? ReasonForStanding { get; set; }

    [Display(Name = "Photo")]
    public string? PhotoUrl { get; set; }

    public string? Email { get; set; }

    [Display(Name = "Bluesky")]
    public string? Bluesky { get; set; }

    [Display(Name = "Mastodon")]
    public string? Mastodon { get; set; }

    [Display(Name = "Instagram")]
    public string? Instagram { get; set; }

    [Display(Name = "Facebook")]
    public string? Facebook { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = false;

    [Display(Name = "Lead candidate")]
    public bool IsLeadCandidate { get; set; } = false;

    public string? UserId { get; set; }

    [Display(Name = "Home Ward")]
    public string? HomeWard { get; set; }

    [Display(Name = "Phone Number")]
    public string? Phone { get; set; }

    public string? Address { get; set; }

    [Display(Name = "Show email publicly")]
    public bool ShowEmail { get; set; } = false;

    [Display(Name = "Show phone number publicly")]
    public bool ShowPhone { get; set; } = false;

    [Display(Name = "Show address publicly")]
    public bool ShowAddress { get; set; } = false;

    [Display(Name = "Allow members to view my email address")]
    public bool AllowMembersToViewEmail { get; set; } = false;

    [Display(Name = "Allow members to view my phone number")]
    public bool AllowMembersToViewPhone { get; set; } = false;

    [Display(Name = "Allow members to view my address")]
    public bool AllowMembersToViewAddress { get; set; } = false;

    [Display(Name = "I am not able to serve as a councillor if elected (e.g. due to work or personal commitments)")]
    public bool CannotServeAsCouncillor { get; set; } = false;

    [Display(Name = "Flexibility to stand elsewhere in Milton Keynes")]
    public string? WardFlexibility { get; set; }

    [Display(Name = "Electoral register address")]
    public string? EligibilityElectorAddress { get; set; }

    [Display(Name = "Residential address (lived here for the past 12 months)")]
    public string? EligibilityResidentialAddress { get; set; }

    [Display(Name = "Main place of work address")]
    public string? EligibilityWorkAddress { get; set; }

    [Display(Name = "Owned or rented land/premises address")]
    public string? EligibilityPropertyAddress { get; set; }

    [NotMapped]
    public bool EligibilityAgeConfirmed { get; set; }

    [NotMapped]
    public bool EligibilityNationalityConfirmed { get; set; }

    [NotMapped]
    public bool EligibilityConnectionConfirmed { get; set; }

    [NotMapped]
    public bool EligibilityDisqualificationConfirmed { get; set; }

    [NotMapped]
    public IFormFile? PhotoFile { get; set; }
}

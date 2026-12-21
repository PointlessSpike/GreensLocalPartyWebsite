using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public sealed class SetupViewModel
{
    [StringLength(200)]
    [DataType(DataType.Password)]
    public string? SetupToken { get; set; }

    [Required, StringLength(160)]
    public string PartyName { get; set; } = "";

    [StringLength(80)]
    public string ShortName { get; set; } = "";

    [Required, EmailAddress, StringLength(254)]
    public string AdministratorEmail { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 12)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password)), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    [StringLength(20)]
    public string PrimaryColour { get; set; } = "#16804b";

    [StringLength(20)]
    public string SecondaryColour { get; set; } = "#0d5030";

    [EmailAddress, StringLength(254)]
    public string? ContactEmail { get; set; }

    [StringLength(1000)]
    public string? ContactAddress { get; set; }

    [StringLength(500)]
    public string WebsiteDescription { get; set; } = "";
}

public sealed class SiteSettingsViewModel
{
    [Required, StringLength(160)]
    public string PartyName { get; set; } = "";

    [StringLength(80)]
    public string ShortName { get; set; } = "";

    [StringLength(20)]
    public string PrimaryColour { get; set; } = "#16804b";

    [StringLength(20)]
    public string SecondaryColour { get; set; } = "#0d5030";

    [EmailAddress, StringLength(254)]
    public string? ContactEmail { get; set; }

    [StringLength(1000)]
    public string? ContactAddress { get; set; }

    [StringLength(500)]
    public string WebsiteDescription { get; set; } = "";

    [StringLength(2000)]
    public string? SocialLinks { get; set; }

    public IFormFile? Logo { get; set; }
    public IFormFile? Favicon { get; set; }
}

public sealed class AdminDashboardViewModel
{
    public required SiteSettings Settings { get; init; }
    public int NewsCount { get; init; }
    public int EventCount { get; init; }
    public int ContactMessageCount { get; init; }
    public bool SmtpConfigured { get; init; }
}

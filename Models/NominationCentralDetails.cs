using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class NominationCentralDetails
{
    public int Id { get; set; }

    [Required, Display(Name = "Registered party name")]
    public string PartyName { get; set; } = "Green Party";

    [Required, Display(Name = "Default local authority")]
    public string LocalAuthority { get; set; } = "Milton Keynes";

    [Required, Display(Name = "Registered emblem name")]
    public string DefaultPartyEmblemName { get; set; } = string.Empty;

    [Display(Name = "Default election agent full name")]
    public string? ElectionAgentName { get; set; }

    [Display(Name = "Default election agent home address (in full)")]
    public string? ElectionAgentAddress { get; set; }

    [Display(Name = "Default election agent office address (in full)")]
    public string? ElectionAgentOfficeAddress { get; set; }

    [Display(Name = "Default election agent phone number")]
    public string? ElectionAgentPhone { get; set; }

    [Display(Name = "Default election agent email address")]
    [EmailAddress]
    public string? ElectionAgentEmail { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

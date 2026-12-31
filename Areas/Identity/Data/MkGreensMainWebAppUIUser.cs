using Microsoft.AspNetCore.Identity;

namespace GreensLocalPartyWebsite.Areas.Identity.Data;

public class GreensLocalPartyWebsiteUser : IdentityUser
{
    public string? Name { get; set; }
    public DateTime? SignedUpAt { get; set; }
}


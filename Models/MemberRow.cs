using GreensLocalPartyWebsite.Areas.Identity.Data;

namespace GreensLocalPartyWebsite.Models;

public record MemberRow(
    GreensLocalPartyWebsiteUser User,
    IList<string> Roles)
{
    public string DisplayName => User.Name ?? User.Email ?? "Unknown";
    public string? Email => User.Email;
}

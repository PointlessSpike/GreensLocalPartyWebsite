using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class MemberSignup
{
    public int ID { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    public DateTime SignedUpAt { get; set; } = DateTime.UtcNow;
}

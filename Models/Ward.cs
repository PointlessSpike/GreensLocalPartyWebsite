using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public sealed class Ward
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [Required, StringLength(80)] public string Code { get; set; } = "";
    public string? BoundaryGeoJson { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PostcodeWard
{
    public int Id { get; set; }
    [Required, StringLength(12)] public string Postcode { get; set; } = "";
    public int WardId { get; set; }
    public Ward Ward { get; set; } = null!;
}

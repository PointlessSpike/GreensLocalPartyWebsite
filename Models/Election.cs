using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GreensLocalPartyWebsite.Models;

public class Election
{
    public int Id { get; set; }

    [Required, StringLength(120), Display(Name = "Election name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(80), Display(Name = "Election type")]
    public string ElectionType { get; set; } = "Local government election";

    [Required, StringLength(120), Display(Name = "Local authority")]
    public string LocalAuthority { get; set; } = "Milton Keynes";

    [Required, DataType(DataType.Date), Display(Name = "Polling day")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
    public DateOnly PollingDay { get; set; }

    [DataType(DataType.Date), Display(Name = "Nomination deadline")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
    public DateOnly? NominationDeadline { get; set; }

    [Display(Name = "Current election")]
    public bool IsCurrent { get; set; }

    [NotMapped]
    public bool IsParliamentary =>
        ElectionType.Contains("parliamentary", StringComparison.OrdinalIgnoreCase);

    public ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();
    public ICollection<ElectionResult> Results { get; set; } = new List<ElectionResult>();
}

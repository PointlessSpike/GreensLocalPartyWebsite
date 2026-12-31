using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationDetails
{
    public int Id { get; set; }

    [Required]
    public int CandidateId { get; set; }
    public Candidate Candidate { get; set; } = null!;

    [Required, StringLength(20), Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required, Display(Name = "Surname")]
    public string LegalSurname { get; set; } = string.Empty;

    [Required, Display(Name = "Other forenames in full")]
    public string LegalForenames { get; set; } = string.Empty;

    [Display(Name = "Commonly used surname")]
    public string? CommonlyUsedSurname { get; set; }

    [Display(Name = "Commonly used forenames")]
    public string? CommonlyUsedForenames { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "Date of birth")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
    public DateTime? DateOfBirth { get; set; }

    [Required, Display(Name = "Home address (in full)")]
    public string HomeAddress { get; set; } = string.Empty;

    [Display(Name = "Keep my home address off published election documents")]
    public bool WithholdHomeAddress { get; set; }

    [Display(Name = "Relevant area for publication")]
    public string? HomeAddressRelevantArea { get; set; }

    [Display(Name = "Country, if home address is outside the UK")]
    public string? HomeAddressCountry { get; set; }

    [Display(Name = "I am registered as a local government elector")]
    public bool QualifiesAsElector { get; set; }

    [Display(Name = "Qualifying address where you are registered to vote")]
    public string? ElectorQualifyingAddress { get; set; }

    [Display(Name = "I have occupied land or premises as owner or tenant")]
    public bool QualifiesThroughProperty { get; set; }

    [Display(Name = "Qualifying land or premises address")]
    public string? PropertyQualifyingAddress { get; set; }

    [Display(Name = "My principal or only place of work is in the area")]
    public bool QualifiesThroughWork { get; set; }

    [Display(Name = "Qualifying main place of work address")]
    public string? WorkQualifyingAddress { get; set; }

    [Display(Name = "I have resided in the area for the preceding 12 months")]
    public bool QualifiesThroughResidence { get; set; }

    [Display(Name = "Qualifying residential address")]
    public string? ResidenceQualifyingAddress { get; set; }

    [Required, Display(Name = "Witness full name")]
    public string WitnessName { get; set; } = string.Empty;

    [Required, Display(Name = "Witness home address (in full)")]
    public string WitnessHomeAddress { get; set; } = string.Empty;

    [Display(Name = "I confirm these details are accurate for my nomination papers")]
    public bool CandidateConfirmed { get; set; }

    public DateTime? CandidateConfirmedAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationOrganiserDetails
{
    public int Id { get; set; }

    [Required]
    public int CandidateId { get; set; }
    public Candidate Candidate { get; set; } = null!;

    [Required, Display(Name = "Electoral area / ward")]
    public string ElectoralArea { get; set; } = string.Empty;

    [Required, Display(Name = "Ballot-paper description")]
    [StringLength(100)]
    public string PartyDescription { get; set; } = "Green Party";

    [Display(Name = "Original certificate of authorisation received")]
    public bool CertificateOfAuthorisationReceived { get; set; }

    [Display(Name = "Request a party emblem")]
    public bool RequestPartyEmblem { get; set; }

    [Display(Name = "Registered emblem name")]
    public string? PartyEmblemName { get; set; }

    [Display(Name = "Proposer full name")]
    public string? ProposerName { get; set; }

    [Display(Name = "Proposer polling district")]
    public string? ProposerPollingDistrict { get; set; }

    [Display(Name = "Proposer elector number")]
    public string? ProposerElectorNumber { get; set; }

    [Display(Name = "Proposer verified on the electoral register")]
    public bool ProposerVerified { get; set; }

    [Display(Name = "Seconder full name")]
    public string? SeconderName { get; set; }

    [Display(Name = "Seconder polling district")]
    public string? SeconderPollingDistrict { get; set; }

    [Display(Name = "Seconder elector number")]
    public string? SeconderElectorNumber { get; set; }

    [Display(Name = "Seconder verified on the electoral register")]
    public bool SeconderVerified { get; set; }

    [Display(Name = "Candidate is their own election agent")]
    public bool CandidateIsOwnElectionAgent { get; set; } = true;

    [Display(Name = "Use central election-agent details")]
    public bool UseCentralElectionAgent { get; set; }

    [Display(Name = "Election agent full name")]
    public string? ElectionAgentName { get; set; }

    [Display(Name = "Election agent home address (in full)")]
    public string? ElectionAgentAddress { get; set; }

    [Display(Name = "Election agent office address (in full)")]
    public string? ElectionAgentOfficeAddress { get; set; }

    [Display(Name = "Election agent phone number")]
    public string? ElectionAgentPhone { get; set; }

    [Display(Name = "Election agent email address")]
    public string? ElectionAgentEmail { get; set; }

    [Display(Name = "Election agent has agreed to act")]
    public bool ElectionAgentAccepted { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

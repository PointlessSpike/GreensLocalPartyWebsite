using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class CandidateContactForm
{
    [Required]
    public int CandidateId { get; set; }

    [Required, StringLength(100), Display(Name = "Your name")]
    public string SenderName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256), Display(Name = "Your email address")]
    public string SenderEmail { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(4000), DataType(DataType.MultilineText)]
    public string Message { get; set; } = string.Empty;
}

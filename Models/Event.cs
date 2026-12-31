using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Event
{
    public int ID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Location { get; set; }
    [ReadOnly(true)]
    [Display(Name = "Created On")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime CreatedOn { get; set; }
    [Display(Name = "Booked For")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime BookedFor { get; set; }
    [Display(Name = "Booked Until")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime BookedUntil { get; set; }
    public byte[]? Image { get; set; }  // Using byte[] for images
    public string? ImageType { get; set; }
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public EventVisibility Visibility { get; set; } = EventVisibility.Public;
    public string? AllowedRoles { get; set; }

    // Not mapped to the database, used only for file upload
    [NotMapped]
    public IFormFile? ImageFile { get; set; }

    [NotMapped]
    [Display(Name = "Allowed roles")]
    public List<string> SelectedRoleNames { get; set; } = [];
}

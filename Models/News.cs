using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class News
{
    public int ID { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Created On")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime CreatedOn { get; set; }

    public string? ImageUrl { get; set; }
    public string? CoverImageUrl { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string ShortDescription { get; set; } = string.Empty;

    // View-only
    [NotMapped]
    public IFormFile? ImageFile { get; set; }

    [NotMapped]
    public IFormFile? CoverImageFile { get; set; }
}
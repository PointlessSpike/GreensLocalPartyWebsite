using System.ComponentModel.DataAnnotations;

public enum EventVisibility
{
    [Display(Name = "Public")]
    Public = 0,

    [Display(Name = "Unlisted")]
    Unlisted = 1,

    [Display(Name = "Restricted to selected roles")]
    Restricted = 2
}

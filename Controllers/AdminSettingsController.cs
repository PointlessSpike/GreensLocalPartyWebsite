using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using GreensLocalPartyWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/settings")]
public sealed class AdminSettingsController(LocalPartyDbContext db, IFileStorage storage) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var settings = await db.SiteSettings.SingleOrDefaultAsync() ?? new SiteSettings();
        return View(ToViewModel(settings));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SiteSettingsViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var settings = await db.SiteSettings.SingleOrDefaultAsync() ?? new SiteSettings();
        settings.PartyName = model.PartyName;
        settings.ShortName = model.ShortName;
        settings.PrimaryColour = model.PrimaryColour;
        settings.SecondaryColour = model.SecondaryColour;
        settings.ContactEmail = model.ContactEmail;
        settings.ContactAddress = model.ContactAddress;
        settings.WebsiteDescription = model.WebsiteDescription;
        settings.SocialLinks = model.SocialLinks;
        settings.IsConfigured = true;

        if (model.Logo is not null)
            settings.LogoPath = await SaveUploadAsync(model.Logo);
        if (model.Favicon is not null)
            settings.FaviconPath = await SaveUploadAsync(model.Favicon);

        if (settings.Id == 0)
            db.SiteSettings.Add(settings);

        await db.SaveChangesAsync();
        TempData["Success"] = "Site settings saved.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> SaveUploadAsync(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        return await storage.SaveAsync(stream, file.FileName);
    }

    private static SiteSettingsViewModel ToViewModel(SiteSettings settings) => new()
    {
        PartyName = settings.PartyName,
        ShortName = settings.ShortName,
        PrimaryColour = settings.PrimaryColour,
        SecondaryColour = settings.SecondaryColour,
        ContactEmail = settings.ContactEmail,
        ContactAddress = settings.ContactAddress,
        WebsiteDescription = settings.WebsiteDescription,
        SocialLinks = settings.SocialLinks
    };
}

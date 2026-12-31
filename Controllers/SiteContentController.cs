using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
public sealed class SiteContentController(GreensLocalPartyWebsiteContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var content = await context.SiteContents
            .OrderBy(item => item.Key)
            .ToListAsync();
        return View(content);
    }

    public async Task<IActionResult> Edit(string key)
    {
        var content = await context.SiteContents.SingleOrDefaultAsync(item => item.Key == key);
        return content == null ? NotFound() : View(content);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SiteContent input)
    {
        if (id != input.Id)
            return NotFound();

        var content = await context.SiteContents.FindAsync(id);
        if (content == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(input);

        content.Title = input.Title;
        content.BodyHtml = input.BodyHtml;
        content.IsPublished = input.IsPublished;
        content.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}

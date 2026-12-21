using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin")]
public sealed class AdminController(LocalPartyDbContext db, IConfiguration configuration) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var settings = await db.SiteSettings.SingleOrDefaultAsync();
        if (settings is null || !settings.IsConfigured)
            return RedirectToAction("Index", "Setup");

        return View(new AdminDashboardViewModel
        {
            Settings = settings,
            NewsCount = await db.News.CountAsync(),
            EventCount = await db.Events.CountAsync(),
            ContactMessageCount = await db.ContactMessages.CountAsync(),
            SmtpConfigured = !string.IsNullOrWhiteSpace(configuration["Smtp:Host"]) &&
                             !string.IsNullOrWhiteSpace(configuration["Contact:Recipient"])
        });
    }
}

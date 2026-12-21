using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using GreensLocalPartyWebsite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GreensLocalPartyWebsite.Controllers;
public sealed class HomeController(LocalPartyDbContext db, IEmailSender emailSender, ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index() => View(new HomePageModel(await db.Events.Where(e => e.StartsAt >= DateTime.UtcNow).OrderBy(e => e.StartsAt).Take(3).ToListAsync(), await db.News.OrderByDescending(n => n.PublishedAt).Take(3).ToListAsync()));
    public IActionResult About() => View();
    public IActionResult GetInvolved() => View();
    public IActionResult Privacy() => View();
    [HttpGet] public IActionResult Contact() => View(new ContactForm());
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Contact(ContactForm form)
    { if (!ModelState.IsValid) return View(form); var saved = new ContactMessage { Name=form.Name, Email=form.Email, Subject=form.Subject, Message=form.Message }; db.ContactMessages.Add(saved); await db.SaveChangesAsync(); try { await emailSender.SendContactAsync(form.Name, form.Email, form.Subject, form.Message); TempData["Success"] = "Thanks — your message has been received."; } catch (Exception ex) { logger.LogError(ex, "Contact email delivery failed"); TempData["Success"] = "Thanks — your message was saved, but email delivery is not currently available."; } return RedirectToAction(nameof(Contact)); }
    [ResponseCache(Duration=0, Location=ResponseCacheLocation.None, NoStore=true)] public IActionResult Error() => View();
}

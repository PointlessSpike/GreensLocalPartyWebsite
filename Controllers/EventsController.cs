using GreensLocalPartyWebsite.Data; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace GreensLocalPartyWebsite.Controllers;
public sealed class EventsController(LocalPartyDbContext db) : Controller { public async Task<IActionResult> Index() => View(await db.Events.Where(e=>e.StartsAt>=DateTime.UtcNow).OrderBy(e=>e.StartsAt).ToListAsync()); }

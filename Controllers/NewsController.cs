using GreensLocalPartyWebsite.Data; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace GreensLocalPartyWebsite.Controllers;
public sealed class NewsController(LocalPartyDbContext db) : Controller { public async Task<IActionResult> Index() => View(await db.News.OrderByDescending(n=>n.PublishedAt).ToListAsync()); }

using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/news")]
public sealed class AdminNewsController(LocalPartyDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await db.News.OrderByDescending(item => item.PublishedAt).ToListAsync());

    [HttpGet("create")]
    public IActionResult Create() => View(new NewsItem());

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewsItem model)
    {
        if (!ModelState.IsValid)
            return View(model);

        db.News.Add(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.News.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NewsItem model)
    {
        if (id != model.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(model);

        db.News.Update(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.News.FindAsync(id);
        if (item is not null)
        {
            db.News.Remove(item);
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}

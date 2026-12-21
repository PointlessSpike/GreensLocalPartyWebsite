using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/events")]
public sealed class AdminEventsController(LocalPartyDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await db.Events.OrderBy(item => item.StartsAt).ToListAsync());

    [HttpGet("create")]
    public IActionResult Create() => View(new EventItem { StartsAt = DateTime.Now.AddDays(7) });

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventItem model)
    {
        if (!ModelState.IsValid)
            return View(model);

        db.Events.Add(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Events.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventItem model)
    {
        if (id != model.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(model);

        db.Events.Update(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Events.FindAsync(id);
        if (item is not null)
        {
            db.Events.Remove(item);
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}

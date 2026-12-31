using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
public class ElectionsController : Controller
{
    private readonly GreensLocalPartyWebsiteContext _context;

    public ElectionsController(GreensLocalPartyWebsiteContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var elections = await _context.Elections
            .Include(e => e.Candidates)
            .Include(e => e.Results)
            .OrderByDescending(e => e.PollingDay)
            .ToListAsync();

        return View(elections);
    }

    public IActionResult Create()
    {
        return View(new Election());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Election election)
    {
        if (!ModelState.IsValid)
            return View(election);

        await SetCurrentElectionAsync(election);
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Election added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var election = await _context.Elections.FindAsync(id);
        return election is null ? NotFound() : View(election);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Election election)
    {
        if (id != election.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(election);

        var existing = await _context.Elections.FindAsync(id);
        if (existing is null)
            return NotFound();

        await SetCurrentElectionAsync(election);
        existing.Name = election.Name;
        existing.ElectionType = election.ElectionType;
        existing.LocalAuthority = election.LocalAuthority;
        existing.PollingDay = election.PollingDay;
        existing.NominationDeadline = election.NominationDeadline;
        existing.IsCurrent = election.IsCurrent;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Election updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var election = await _context.Elections
            .Include(e => e.Candidates)
            .Include(e => e.Results)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (election is null)
            return NotFound();

        return View(election);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var election = await _context.Elections
            .Include(e => e.Candidates)
            .Include(e => e.Results)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (election is null)
            return NotFound();

        if (election.Candidates.Count != 0 || election.Results.Count != 0)
        {
            TempData["Error"] = "This election cannot be deleted while candidates or results use it.";
            return RedirectToAction(nameof(Index));
        }

        _context.Elections.Remove(election);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Election deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SetCurrentElectionAsync(Election election)
    {
        if (!election.IsCurrent)
            return;

        await _context.Elections
            .Where(existing => existing.Id != election.Id && existing.IsCurrent)
            .ExecuteUpdateAsync(setters => setters.SetProperty(existing => existing.IsCurrent, false));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
public class ElectionResultsController : Controller
{
    private readonly GreensLocalPartyWebsiteContext _context;

    public ElectionResultsController(GreensLocalPartyWebsiteContext context)
    {
        _context = context;
    }

    // GET: ElectionResults/Create?candidateId=5
    public async Task<IActionResult> Create(int? candidateId)
    {
        await PopulateCandidateDropdown(candidateId);
        var result = new ElectionResult();
        if (candidateId.HasValue)
        {
            result.CandidateId = candidateId.Value;
            var candidate = await _context.Candidates.FindAsync(candidateId.Value);
            if (candidate != null)
            {
                result.Ward = candidate.Ward;
                result.ElectionYear = candidate.ElectionYear;
                result.ElectionId = candidate.ElectionId;
            }
        }
        await PopulateElectionDropdown(result.ElectionId);
        return View(result);
    }

    // POST: ElectionResults/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ElectionResult result)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCandidateDropdown(result.CandidateId);
            await PopulateElectionDropdown(result.ElectionId);
            return View(result);
        }

        _context.Add(result);
        await _context.SaveChangesAsync();
        return RedirectToAction("Details", "Candidates", new { id = result.CandidateId });
    }

    // GET: ElectionResults/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var result = await _context.ElectionResults.FindAsync(id);
        if (result == null) return NotFound();
        await PopulateCandidateDropdown(result.CandidateId);
        await PopulateElectionDropdown(result.ElectionId);
        return View(result);
    }

    // POST: ElectionResults/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ElectionResult result)
    {
        if (id != result.ID) return NotFound();
        if (!ModelState.IsValid)
        {
            await PopulateCandidateDropdown(result.CandidateId);
            await PopulateElectionDropdown(result.ElectionId);
            return View(result);
        }

        _context.Update(result);
        await _context.SaveChangesAsync();
        return RedirectToAction("Details", "Candidates", new { id = result.CandidateId });
    }

    // GET: ElectionResults/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var result = await _context.ElectionResults
            .Include(r => r.Candidate)
            .FirstOrDefaultAsync(r => r.ID == id);
        if (result == null) return NotFound();
        return View(result);
    }

    // POST: ElectionResults/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _context.ElectionResults.FindAsync(id);
        int candidateId = result?.CandidateId ?? 0;
        if (result != null) _context.ElectionResults.Remove(result);
        await _context.SaveChangesAsync();
        return RedirectToAction("Details", "Candidates", new { id = candidateId });
    }

    private async Task PopulateCandidateDropdown(int? selectedId)
    {
        var candidates = await _context.Candidates
            .OrderBy(c => c.Name)
            .Select(c => new { c.ID, Display = c.Name + " (" + c.Ward + ")" })
            .ToListAsync();
        ViewBag.CandidateId = new SelectList(candidates, "ID", "Display", selectedId);
    }

    private async Task PopulateElectionDropdown(int? selectedId)
    {
        var elections = await _context.Elections
            .OrderByDescending(e => e.PollingDay)
            .ToListAsync();
        var options = elections.Select(e => new { e.Id, Display = $"{e.Name} ({e.PollingDay:dd/MM/yyyy})" });
        ViewBag.ElectionId = new SelectList(options, "Id", "Display", selectedId);
    }
}

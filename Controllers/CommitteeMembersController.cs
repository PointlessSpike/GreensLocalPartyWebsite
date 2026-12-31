using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

public class CommitteeMembersController : Controller
{
    private readonly GreensLocalPartyWebsiteContext _context;
    private readonly IBlobStorageService _blobStorage;
    private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;

    public CommitteeMembersController(
        GreensLocalPartyWebsiteContext context,
        IBlobStorageService blobStorage,
        UserManager<GreensLocalPartyWebsiteUser> userManager)
    {
        _context = context;
        _blobStorage = blobStorage;
        _userManager = userManager;
    }

    // GET: CommitteeMembers
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
    {
        var members = await _context.CommitteeMembers
            .Include(m => m.LinkedUser)
            .OrderBy(m => m.SortOrder)
            .ThenBy(m => m.Name)
            .ToListAsync();
        return View(members);
    }

    // GET: CommitteeMembers/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        await PopulateUsersAsync();
        return View();
    }

    // POST: CommitteeMembers/Create
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CommitteeMember member)
    {
        if (!ModelState.IsValid)
        {
            await PopulateUsersAsync();
            return View(member);
        }

        if (member.PhotoFile != null)
            member.PhotoUrl = await _blobStorage.UploadAsync(member.PhotoFile, "committee-photos");

        _context.Add(member);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: CommitteeMembers/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var member = await _context.CommitteeMembers.FindAsync(id);
        if (member == null) return NotFound();
        await PopulateUsersAsync();
        return View(member);
    }

    // POST: CommitteeMembers/Edit/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CommitteeMember member)
    {
        if (id != member.ID) return NotFound();

        var existing = await _context.CommitteeMembers.FirstOrDefaultAsync(m => m.ID == id);
        if (existing == null) return NotFound();
        if (!ModelState.IsValid)
        {
            await PopulateUsersAsync();
            return View(member);
        }

        existing.Name = member.Name;
        existing.Roles = member.Roles;
        existing.SortOrder = member.SortOrder;
        existing.IsActive = member.IsActive;
        existing.UserId = member.UserId;

        if (member.PhotoFile != null)
            existing.PhotoUrl = await _blobStorage.UploadAsync(member.PhotoFile, "committee-photos");

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: CommitteeMembers/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var member = await _context.CommitteeMembers
            .Include(m => m.LinkedUser)
            .FirstOrDefaultAsync(m => m.ID == id);
        if (member == null) return NotFound();
        return View(member);
    }

    // POST: CommitteeMembers/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var member = await _context.CommitteeMembers.FindAsync(id);
        if (member != null) _context.CommitteeMembers.Remove(member);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateUsersAsync()
    {
        ViewBag.Users = await _userManager.Users
            .OrderBy(u => u.Name ?? u.Email)
            .Select(u => new SelectListItem(
                u.Name != null && u.Email != null ? $"{u.Name} ({u.Email})" : (u.Name ?? u.Email ?? u.UserName ?? "Unknown"),
                u.Id))
            .ToListAsync();
    }
}

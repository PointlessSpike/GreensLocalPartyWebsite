using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
public class MemberSignupsController : Controller
{
    private const string CandidateSelectionTeamRole = "CandidateSelectionTeam";

    private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;

    public MemberSignupsController(UserManager<GreensLocalPartyWebsiteUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: MemberSignups
    public async Task<IActionResult> Index()
    {
        var rows = new List<MemberRow>();
        foreach (var user in _userManager.Users.OrderBy(u => u.Name ?? u.Email).ToList())
        {
            var roles = await _userManager.GetRolesAsync(user);
            rows.Add(new MemberRow(user, roles));
        }
        return View(rows);
    }

    // POST: MemberSignups/Promote
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Promote(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        await _userManager.AddToRoleAsync(user, "Admin");
        return RedirectToAction(nameof(Index));
    }

    // POST: MemberSignups/Demote
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Demote(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        if (user.UserName == User.Identity!.Name)
        {
            TempData["Error"] = "You cannot remove your own Admin role.";
            return RedirectToAction(nameof(Index));
        }
        await _userManager.RemoveFromRoleAsync(user, "Admin");
        return RedirectToAction(nameof(Index));
    }

    // POST: MemberSignups/AddToSelectionTeam
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToSelectionTeam(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        await _userManager.AddToRoleAsync(user, CandidateSelectionTeamRole);
        return RedirectToAction(nameof(Index));
    }

    // POST: MemberSignups/RemoveFromSelectionTeam
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromSelectionTeam(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        await _userManager.RemoveFromRoleAsync(user, CandidateSelectionTeamRole);
        return RedirectToAction(nameof(Index));
    }

    // GET: MemberSignups/Edit/id
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        return View(user);
    }

    // POST: MemberSignups/Edit/id
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, string name)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        user.Name = name;
        await _userManager.UpdateAsync(user);
        return RedirectToAction(nameof(Index));
    }

    // GET: MemberSignups/Delete/id
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        return View(user);
    }

    // POST: MemberSignups/Delete/id
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user != null) await _userManager.DeleteAsync(user);
        return RedirectToAction(nameof(Index));
    }

    // GET: MemberSignups/Export
    public IActionResult Export()
    {
        var csv = new StringBuilder();
        csv.AppendLine("Name,Email,SignedUpAt");
        foreach (var user in _userManager.Users.OrderBy(u => u.Name ?? u.Email).ToList())
            csv.AppendLine($"{CsvEscape(user.Name ?? string.Empty)},{CsvEscape(user.Email ?? string.Empty)},{(user.SignedUpAt.HasValue ? user.SignedUpAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty)}");
        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"members-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string CsvEscape(string value) =>
        value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}

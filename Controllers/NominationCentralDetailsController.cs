using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin,CandidateSelectionTeam")]
public class NominationCentralDetailsController : Controller
{
    private readonly GreensLocalPartyWebsiteContext _context;

    public NominationCentralDetailsController(GreensLocalPartyWebsiteContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Edit()
    {
        var details = await _context.NominationCentralDetails.SingleOrDefaultAsync()
            ?? new NominationCentralDetails();
        return View(details);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(NominationCentralDetails details)
    {
        if (!ModelState.IsValid)
            return View(details);

        var existing = await _context.NominationCentralDetails.SingleOrDefaultAsync();
        if (existing == null)
        {
            details.UpdatedAt = DateTime.UtcNow;
            _context.NominationCentralDetails.Add(details);
        }
        else
        {
            existing.PartyName = details.PartyName;
            existing.LocalAuthority = details.LocalAuthority;
            existing.DefaultPartyEmblemName = details.DefaultPartyEmblemName;
            existing.ElectionAgentName = details.ElectionAgentName;
            existing.ElectionAgentAddress = details.ElectionAgentAddress;
            existing.ElectionAgentOfficeAddress = details.ElectionAgentOfficeAddress;
            existing.ElectionAgentPhone = details.ElectionAgentPhone;
            existing.ElectionAgentEmail = details.ElectionAgentEmail;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Central nomination details saved.";
        return RedirectToAction(nameof(Edit));
    }
}

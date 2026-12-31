using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin,CandidateSelectionTeam")]
public class NominationOrganiserDetailsController : Controller
{
    private readonly GreensLocalPartyWebsiteContext _context;

    public NominationOrganiserDetailsController(GreensLocalPartyWebsiteContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Edit(int candidateId)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .FirstOrDefaultAsync(c => c.ID == candidateId);
        if (candidate == null)
            return NotFound();

        var centralDetails = await _context.NominationCentralDetails.SingleOrDefaultAsync();
        var details = await _context.CandidateNominationOrganiserDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId)
            ?? new CandidateNominationOrganiserDetails
            {
                CandidateId = candidateId,
                ElectoralArea = candidate.Ward ?? string.Empty,
                PartyDescription = centralDetails?.PartyName ?? "Green Party",
                UseCentralElectionAgent = HasCentralElectionAgent(centralDetails),
                CandidateIsOwnElectionAgent = !HasCentralElectionAgent(centralDetails)
            };

        ViewBag.Candidate = candidate;
        ViewBag.CentralDetails = centralDetails;
        PopulateWardOptions();
        return View(details);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int candidateId, CandidateNominationOrganiserDetails details)
    {
        if (candidateId != details.CandidateId)
            return NotFound();

        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .FirstOrDefaultAsync(c => c.ID == candidateId);
        if (candidate == null)
            return NotFound();

        var centralDetails = await _context.NominationCentralDetails.SingleOrDefaultAsync();
        ModelState.Remove("Candidate");
        ValidateDetails(details, centralDetails);
        if (!ModelState.IsValid)
        {
            ViewBag.Candidate = candidate;
            ViewBag.CentralDetails = centralDetails;
            PopulateWardOptions();
            return View(details);
        }

        var existing = await _context.CandidateNominationOrganiserDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        if (existing == null)
        {
            details.UpdatedAt = DateTime.UtcNow;
            _context.CandidateNominationOrganiserDetails.Add(details);
        }
        else
        {
            CopyDetails(details, existing);
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Organiser nomination details saved.";
        return RedirectToAction(nameof(Edit), new { candidateId });
    }

    private void ValidateDetails(CandidateNominationOrganiserDetails details, NominationCentralDetails? centralDetails)
    {
        if (details.PartyDescription.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 6)
            ModelState.AddModelError(nameof(details.PartyDescription), "The ballot-paper description must contain no more than six words.");

        if (details.UseCentralElectionAgent)
        {
            if (!HasCentralElectionAgent(centralDetails))
                ModelState.AddModelError(nameof(details.UseCentralElectionAgent), "Complete the central election-agent details before using them.");
        }
        else if (!details.CandidateIsOwnElectionAgent)
        {
            AddRequiredError(details.ElectionAgentName, nameof(details.ElectionAgentName), "Election agent name is required.");
            AddRequiredError(details.ElectionAgentAddress, nameof(details.ElectionAgentAddress), "Election agent home address is required.");
            AddRequiredError(details.ElectionAgentOfficeAddress, nameof(details.ElectionAgentOfficeAddress), "Election agent office address is required.");
            if (!details.ElectionAgentAccepted)
                ModelState.AddModelError(nameof(details.ElectionAgentAccepted), "Confirm that the election agent has agreed to act.");
        }
    }

    private void AddRequiredError(string? value, string fieldName, string error)
    {
        if (string.IsNullOrWhiteSpace(value))
            ModelState.AddModelError(fieldName, error);
    }

    private static void CopyDetails(CandidateNominationOrganiserDetails source, CandidateNominationOrganiserDetails destination)
    {
        destination.ElectoralArea = source.ElectoralArea;
        destination.PartyDescription = source.PartyDescription;
        destination.CertificateOfAuthorisationReceived = source.CertificateOfAuthorisationReceived;
        destination.ProposerName = source.ProposerName;
        destination.ProposerPollingDistrict = source.ProposerPollingDistrict;
        destination.ProposerElectorNumber = source.ProposerElectorNumber;
        destination.ProposerVerified = source.ProposerVerified;
        destination.SeconderName = source.SeconderName;
        destination.SeconderPollingDistrict = source.SeconderPollingDistrict;
        destination.SeconderElectorNumber = source.SeconderElectorNumber;
        destination.SeconderVerified = source.SeconderVerified;
        destination.CandidateIsOwnElectionAgent = source.CandidateIsOwnElectionAgent;
        destination.UseCentralElectionAgent = source.UseCentralElectionAgent;
        destination.ElectionAgentName = source.ElectionAgentName;
        destination.ElectionAgentAddress = source.ElectionAgentAddress;
        destination.ElectionAgentOfficeAddress = source.ElectionAgentOfficeAddress;
        destination.ElectionAgentPhone = source.ElectionAgentPhone;
        destination.ElectionAgentEmail = source.ElectionAgentEmail;
        destination.ElectionAgentAccepted = source.ElectionAgentAccepted;
    }

    private static bool HasCentralElectionAgent(NominationCentralDetails? details) =>
        details is not null &&
        !string.IsNullOrWhiteSpace(details.ElectionAgentName) &&
        !string.IsNullOrWhiteSpace(details.ElectionAgentAddress) &&
        !string.IsNullOrWhiteSpace(details.ElectionAgentOfficeAddress);

    private void PopulateWardOptions()
    {
        ViewBag.WardOptions = MiltonKeynesWards.All
            .Select(ward => new SelectListItem(ward, ward))
            .ToList();
    }

}

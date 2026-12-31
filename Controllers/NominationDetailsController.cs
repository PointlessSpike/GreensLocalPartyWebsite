using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

public class NominationDetailsController : Controller
{
    private const string CandidateSelectionTeamRole = "CandidateSelectionTeam";
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(14);

    private readonly GreensLocalPartyWebsiteContext _context;
    private readonly IEmailService _emailService;
    private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;
    private readonly INominationPackService _nominationPackService;
    private readonly IBlobStorageService _blobStorage;

    public NominationDetailsController(
        GreensLocalPartyWebsiteContext context,
        IEmailService emailService,
        UserManager<GreensLocalPartyWebsiteUser> userManager,
        INominationPackService nominationPackService,
        IBlobStorageService blobStorage)
    {
        _context = context;
        _emailService = emailService;
        _userManager = userManager;
        _nominationPackService = nominationPackService;
        _blobStorage = blobStorage;
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> SendInvitation(int candidateId)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .SingleOrDefaultAsync(c => c.ID == candidateId);
        if (candidate == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(candidate.Email))
        {
            TempData["Error"] = "An email address is required before an invitation can be sent.";
            return RedirectToAction("Details", "Candidates", new { id = candidateId });
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-", StringComparison.Ordinal)
            .Replace("/", "_", StringComparison.Ordinal)
            .TrimEnd('=');
        var expiresAt = DateTime.UtcNow.Add(InvitationLifetime);
        var activeInvitations = await _context.CandidateNominationInvitations
            .Where(i => i.CandidateId == candidateId && i.UsedAt == null)
            .ToListAsync();
        foreach (var activeInvitation in activeInvitations)
            activeInvitation.UsedAt = DateTime.UtcNow;

        _context.CandidateNominationInvitations.Add(new CandidateNominationInvitation
        {
            CandidateId = candidateId,
            TokenHash = HashToken(token),
            ExpiresAt = expiresAt,
            CreatedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        });
        await _context.SaveChangesAsync();

        var detailsUrl = Url.Action(nameof(Complete), "NominationDetails", new { token }, Request.Scheme)
            ?? throw new InvalidOperationException("Could not generate the nomination details URL.");
        await _emailService.SendCandidateNominationInvitationAsync(candidate.Name, candidate.Email, detailsUrl, expiresAt);

        TempData["Success"] = $"A nomination-details invitation has been sent to {candidate.Email}.";
        return RedirectToAction("Details", "Candidates", new { id = candidateId });
    }

    [AllowAnonymous]
    public async Task<IActionResult> Complete(string? token)
    {
        var invitation = await FindValidInvitationAsync(token);
        if (invitation == null)
            return View("InvalidInvitation");

        PreventSensitiveResponseCaching();
        return View(new CandidateNominationDetailsViewModel
        {
            Token = token!,
            Candidate = invitation.Candidate,
            Details = await BuildDetailsAsync(invitation.Candidate)
        });
    }

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> Complete(CandidateNominationDetailsViewModel model)
    {
        var invitation = await FindValidInvitationAsync(model.Token);
        if (invitation == null)
            return View("InvalidInvitation");

        PreventSensitiveResponseCaching();
        ModelState.Remove("Candidate");
        ModelState.Remove("Details.Candidate");
        ValidateDetails(model.Details);
        if (!ModelState.IsValid)
        {
            model.Candidate = invitation.Candidate;
            return View(model);
        }

        var existing = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == invitation.CandidateId);
        if (existing == null)
        {
            existing = model.Details;
            existing.CandidateId = invitation.CandidateId;
            _context.CandidateNominationDetails.Add(existing);
        }
        else
        {
            CopyDetails(model.Details, existing);
        }

        existing.CandidateConfirmedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;

        var invitations = await _context.CandidateNominationInvitations
            .Where(i => i.CandidateId == invitation.CandidateId && i.UsedAt == null)
            .ToListAsync();
        foreach (var activeInvitation in invitations)
            activeInvitation.UsedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        var reviewUrl = Url.Action(nameof(Review), "NominationDetails", new { candidateId = invitation.CandidateId }, Request.Scheme)
            ?? throw new InvalidOperationException("Could not generate the nomination review URL.");
        await _emailService.SendCandidateNominationDetailsSubmittedNotificationAsync(
            invitation.Candidate.Name,
            reviewUrl,
            await GetCandidateSelectionTeamEmailAddressesAsync());
        return View("Completed");
    }

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> SaveDraft(CandidateNominationDetailsViewModel model)
    {
        var invitation = await FindValidInvitationAsync(model.Token);
        if (invitation == null)
            return View("InvalidInvitation");

        var existing = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == invitation.CandidateId);
        if (existing == null)
        {
            existing = model.Details;
            existing.CandidateId = invitation.CandidateId;
            _context.CandidateNominationDetails.Add(existing);
        }
        else
        {
            CopyDetails(model.Details, existing);
        }

        // A draft is not a legal confirmation, even if its checkbox was posted.
        existing.CandidateConfirmed = false;
        existing.CandidateConfirmedAt = null;
        existing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Your draft has been saved. Use the same link to continue before it expires.";
        return RedirectToAction(nameof(Complete), new { token = model.Token });
    }

    [Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> Review(int candidateId)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .SingleOrDefaultAsync(c => c.ID == candidateId);
        if (candidate == null)
            return NotFound();

        var details = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        var organiserDetails = await _context.CandidateNominationOrganiserDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        var centralDetails = await _context.NominationCentralDetails.SingleOrDefaultAsync();
        var missingItems = GetMissingItems(details);
        var organiserMissingItems = GetOrganiserMissingItems(candidate.Election, organiserDetails, centralDetails);

        PreventSensitiveResponseCaching();
        return View(new CandidateNominationReviewViewModel
        {
            Candidate = candidate,
            Details = details,
            IsReady = missingItems.Count == 0,
            MissingItems = missingItems,
            OrganiserMissingItems = organiserMissingItems,
            Packs = await _context.CandidateNominationPacks
                .Where(pack => pack.CandidateId == candidateId)
                .OrderByDescending(pack => pack.GeneratedAt)
                .ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> GeneratePack(int candidateId)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .SingleOrDefaultAsync(c => c.ID == candidateId);
        if (candidate?.Election == null)
            return NotFound();

        var details = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        var organiserDetails = await _context.CandidateNominationOrganiserDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        var centralDetails = await _context.NominationCentralDetails.SingleOrDefaultAsync();
        var missingItems = GetMissingItems(details)
            .Concat(GetOrganiserMissingItems(candidate.Election, organiserDetails, centralDetails))
            .ToList();
        if (missingItems.Count > 0)
        {
            TempData["Error"] = "Complete all candidate and organiser nomination details before generating a pack.";
            return RedirectToAction(nameof(Review), new { candidateId });
        }

        var pack = await _nominationPackService.GenerateAsync(
            candidate,
            candidate.Election,
            details!,
            organiserDetails!,
            centralDetails!,
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
        TempData["Success"] = $"Nomination pack generated: {pack.FileName}.";
        return RedirectToAction(nameof(Review), new { candidateId });
    }

    [Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> DownloadPack(int id)
    {
        var pack = await _context.CandidateNominationPacks.FindAsync(id);
        if (pack == null)
            return NotFound();

        PreventSensitiveResponseCaching();
        var content = await _blobStorage.DownloadAsync("nomination-paperwork", pack.BlobName);
        return File(content, "application/pdf", pack.FileName);
    }

    [Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> Edit(int candidateId)
    {
        var candidate = await _context.Candidates.FindAsync(candidateId);
        if (candidate == null)
            return NotFound();

        var details = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        if (details == null)
        {
            TempData["Error"] = "The candidate has not submitted nomination details yet.";
            return RedirectToAction(nameof(Review), new { candidateId });
        }

        PreventSensitiveResponseCaching();
        return View(nameof(Complete), new CandidateNominationDetailsViewModel
        {
            IsStaffEdit = true,
            Candidate = candidate,
            Details = details
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,CandidateSelectionTeam")]
    public async Task<IActionResult> Edit(int candidateId, CandidateNominationDetailsViewModel model)
    {
        var candidate = await _context.Candidates.FindAsync(candidateId);
        if (candidate == null)
            return NotFound();

        var existing = await _context.CandidateNominationDetails
            .SingleOrDefaultAsync(d => d.CandidateId == candidateId);
        if (existing == null)
            return NotFound();

        PreventSensitiveResponseCaching();
        ModelState.Remove("Candidate");
        ModelState.Remove("Details.Candidate");
        ValidateDetails(model.Details, requireCandidateConfirmation: false);
        if (!ModelState.IsValid)
        {
            model.IsStaffEdit = true;
            model.Candidate = candidate;
            return View(nameof(Complete), model);
        }

        var candidateConfirmed = existing.CandidateConfirmed;
        var candidateConfirmedAt = existing.CandidateConfirmedAt;
        CopyDetails(model.Details, existing);
        existing.CandidateConfirmed = candidateConfirmed;
        existing.CandidateConfirmedAt = candidateConfirmedAt;
        existing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Candidate nomination details updated.";
        return RedirectToAction(nameof(Review), new { candidateId });
    }

    private async Task<CandidateNominationInvitation?> FindValidInvitationAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var tokenHash = HashToken(token);
        return await _context.CandidateNominationInvitations
            .Include(i => i.Candidate)
            .SingleOrDefaultAsync(i => i.TokenHash == tokenHash
                && i.UsedAt == null
                && i.ExpiresAt > DateTime.UtcNow);
    }

    private async Task<CandidateNominationDetails> BuildDetailsAsync(Candidate candidate)
    {
        var existing = await _context.CandidateNominationDetails
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.CandidateId == candidate.ID);
        if (existing != null)
            return existing;

        return new CandidateNominationDetails
        {
            CandidateId = candidate.ID,
            HomeAddress = candidate.Address ?? string.Empty,
            ElectorQualifyingAddress = candidate.EligibilityElectorAddress,
            PropertyQualifyingAddress = candidate.EligibilityPropertyAddress,
            WorkQualifyingAddress = candidate.EligibilityWorkAddress,
            ResidenceQualifyingAddress = candidate.EligibilityResidentialAddress,
            QualifiesAsElector = !string.IsNullOrWhiteSpace(candidate.EligibilityElectorAddress),
            QualifiesThroughProperty = !string.IsNullOrWhiteSpace(candidate.EligibilityPropertyAddress),
            QualifiesThroughWork = !string.IsNullOrWhiteSpace(candidate.EligibilityWorkAddress),
            QualifiesThroughResidence = !string.IsNullOrWhiteSpace(candidate.EligibilityResidentialAddress)
        };
    }

    private void ValidateDetails(CandidateNominationDetails details, bool requireCandidateConfirmation = true)
    {
        if (requireCandidateConfirmation && !details.CandidateConfirmed)
            ModelState.AddModelError(nameof(details.CandidateConfirmed), "You must confirm that these details are accurate.");

        if (!details.QualifiesAsElector && !details.QualifiesThroughProperty &&
            !details.QualifiesThroughWork && !details.QualifiesThroughResidence)
        {
            ModelState.AddModelError(string.Empty, "Select at least one qualification for standing.");
        }

        AddAddressError(details.QualifiesAsElector, details.ElectorQualifyingAddress, nameof(details.ElectorQualifyingAddress));
        AddAddressError(details.QualifiesThroughProperty, details.PropertyQualifyingAddress, nameof(details.PropertyQualifyingAddress));
        AddAddressError(details.QualifiesThroughWork, details.WorkQualifyingAddress, nameof(details.WorkQualifyingAddress));
        AddAddressError(details.QualifiesThroughResidence, details.ResidenceQualifyingAddress, nameof(details.ResidenceQualifyingAddress));

        if (details.WithholdHomeAddress &&
            string.IsNullOrWhiteSpace(details.HomeAddressRelevantArea) &&
            string.IsNullOrWhiteSpace(details.HomeAddressCountry))
        {
            ModelState.AddModelError(nameof(details.HomeAddressRelevantArea), "Provide the relevant area or country for publication.");
        }
    }

    private void AddAddressError(bool selected, string? address, string fieldName)
    {
        if (selected && string.IsNullOrWhiteSpace(address))
            ModelState.AddModelError(fieldName, "Provide the qualifying address for this selected qualification.");
    }

    private static List<string> GetMissingItems(CandidateNominationDetails? details)
    {
        if (details == null)
            return ["Candidate has not completed their nomination details."];

        var missing = new List<string>();
        if (!details.CandidateConfirmed) missing.Add("Candidate confirmation");
        if (string.IsNullOrWhiteSpace(details.Title) || string.IsNullOrWhiteSpace(details.LegalSurname) || string.IsNullOrWhiteSpace(details.LegalForenames)) missing.Add("Legal name");
        if (details.DateOfBirth == null) missing.Add("Date of birth");
        if (string.IsNullOrWhiteSpace(details.HomeAddress)) missing.Add("Home address");
        if (string.IsNullOrWhiteSpace(details.WitnessName) || string.IsNullOrWhiteSpace(details.WitnessHomeAddress)) missing.Add("Witness details");
        if (!details.QualifiesAsElector && !details.QualifiesThroughProperty && !details.QualifiesThroughWork && !details.QualifiesThroughResidence)
            missing.Add("At least one qualification");
        return missing;
    }

    private static List<string> GetOrganiserMissingItems(
        Election? election,
        CandidateNominationOrganiserDetails? details,
        NominationCentralDetails? centralDetails)
    {
        if (election == null)
            return ["Candidate election"];
        if (details == null)
            return ["Organiser nomination details"];

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(details.ElectoralArea)) missing.Add("Electoral area / ward");
        if (string.IsNullOrWhiteSpace(details.PartyDescription)) missing.Add("Ballot-paper description");
        if (!details.CertificateOfAuthorisationReceived) missing.Add("Original certificate of authorisation");
        if (centralDetails == null || string.IsNullOrWhiteSpace(centralDetails.DefaultPartyEmblemName))
            missing.Add("Central registered emblem name");
        if (details.UseCentralElectionAgent &&
            (centralDetails == null || string.IsNullOrWhiteSpace(centralDetails.ElectionAgentName) ||
             string.IsNullOrWhiteSpace(centralDetails.ElectionAgentAddress) ||
             string.IsNullOrWhiteSpace(centralDetails.ElectionAgentOfficeAddress)))
            missing.Add("Central election-agent details");
        if (!details.CandidateIsOwnElectionAgent && !details.UseCentralElectionAgent &&
            (string.IsNullOrWhiteSpace(details.ElectionAgentName) ||
             string.IsNullOrWhiteSpace(details.ElectionAgentAddress) ||
             string.IsNullOrWhiteSpace(details.ElectionAgentOfficeAddress) ||
             !details.ElectionAgentAccepted))
            missing.Add("Election-agent details and acceptance");
        return missing;
    }

    private static void CopyDetails(CandidateNominationDetails source, CandidateNominationDetails destination)
    {
        destination.LegalSurname = source.LegalSurname;
        destination.LegalForenames = source.LegalForenames;
        destination.Title = source.Title;
        destination.CommonlyUsedSurname = source.CommonlyUsedSurname;
        destination.CommonlyUsedForenames = source.CommonlyUsedForenames;
        destination.DateOfBirth = source.DateOfBirth;
        destination.HomeAddress = source.HomeAddress;
        destination.WithholdHomeAddress = source.WithholdHomeAddress;
        destination.HomeAddressRelevantArea = source.HomeAddressRelevantArea;
        destination.HomeAddressCountry = source.HomeAddressCountry;
        destination.QualifiesAsElector = source.QualifiesAsElector;
        destination.ElectorQualifyingAddress = source.ElectorQualifyingAddress;
        destination.QualifiesThroughProperty = source.QualifiesThroughProperty;
        destination.PropertyQualifyingAddress = source.PropertyQualifyingAddress;
        destination.QualifiesThroughWork = source.QualifiesThroughWork;
        destination.WorkQualifyingAddress = source.WorkQualifyingAddress;
        destination.QualifiesThroughResidence = source.QualifiesThroughResidence;
        destination.ResidenceQualifyingAddress = source.ResidenceQualifyingAddress;
        destination.WitnessName = source.WitnessName;
        destination.WitnessHomeAddress = source.WitnessHomeAddress;
        destination.CandidateConfirmed = source.CandidateConfirmed;
    }

    private void PreventSensitiveResponseCaching()
    {
        Response.Headers.CacheControl = "no-store, no-cache";
        Response.Headers.Pragma = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private async Task<IReadOnlyCollection<string>> GetCandidateSelectionTeamEmailAddressesAsync()
    {
        var users = await _userManager.GetUsersInRoleAsync(CandidateSelectionTeamRole);
        return users
            .Select(user => user.Email)
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => email!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

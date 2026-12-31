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

public class CandidatesController : Controller
{
    private const string CandidateSelectionTeamRole = "CandidateSelectionTeam";
    private readonly GreensLocalPartyWebsiteContext _context;
    private readonly IBlobStorageService _blobStorage;
    private readonly IEmailService _emailService;
    private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;

    public CandidatesController(
        GreensLocalPartyWebsiteContext context,
        IBlobStorageService blobStorage,
        IEmailService emailService,
        UserManager<GreensLocalPartyWebsiteUser> userManager)
    {
        _context = context;
        _blobStorage = blobStorage;
        _emailService = emailService;
        _userManager = userManager;
    }

    // GET: Candidates/AdminIndex — admin table view with ward counts
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminIndex(int? electionId)
    {
        var elections = await _context.Elections
            .OrderByDescending(e => e.PollingDay)
            .ToListAsync();

        var selectedElectionId = electionId is not null && elections.Any(e => e.Id == electionId.Value)
            ? electionId
            : null;

        var candidatesQuery = _context.Candidates.AsQueryable();
        if (selectedElectionId is not null)
            candidatesQuery = candidatesQuery.Where(c => c.ElectionId == selectedElectionId.Value);

        var candidates = await candidatesQuery
            .Include(c => c.Election)
            .OrderBy(c => c.Ward)
            .ThenByDescending(c => c.IsLeadCandidate)
            .ThenBy(c => c.Name)
            .ToListAsync();

        var candidateDetailsComplete = await _context.CandidateNominationDetails
            .Where(d => d.CandidateConfirmed)
            .Select(d => d.CandidateId)
            .ToListAsync();
        var organiserDetailsComplete = await _context.CandidateNominationOrganiserDetails
            .Select(d => d.CandidateId)
            .ToListAsync();
        var centralNominationDetails = await _context.NominationCentralDetails.SingleOrDefaultAsync();

        ViewBag.CandidateDetailsComplete = candidateDetailsComplete.ToHashSet();
        ViewBag.OrganiserDetailsComplete = organiserDetailsComplete.ToHashSet();
        ViewBag.CentralNominationDetailsComplete = centralNominationDetails is not null &&
            !string.IsNullOrWhiteSpace(centralNominationDetails.PartyName) &&
            !string.IsNullOrWhiteSpace(centralNominationDetails.LocalAuthority);
        ViewBag.Elections = elections;
        ViewBag.SelectedElectionId = selectedElectionId;
        return View(candidates);
    }

    // GET: Candidates
    public async Task<IActionResult> Index(int? electionId)
    {
        var elections = await _context.Elections
            .Where(e => e.Candidates.Any(c => c.IsActive))
            .OrderByDescending(e => e.PollingDay)
            .ToListAsync();

        var selectedElection = electionId is not null
            ? elections.SingleOrDefault(e => e.Id == electionId.Value)
            : elections.FirstOrDefault(e => e.IsCurrent) ?? elections.FirstOrDefault();

        IQueryable<Candidate> candidatesQuery = _context.Candidates
            .Include(c => c.Election)
            .Where(c => c.IsActive);
        if (selectedElection is null)
            candidatesQuery = candidatesQuery.Where(c => false);
        else
            candidatesQuery = candidatesQuery.Where(c => c.ElectionId == selectedElection.Id);

        var candidates = await candidatesQuery
            .OrderBy(c => c.Ward)
            .ThenByDescending(c => c.IsLeadCandidate)
            .ThenBy(c => c.Name)
            .ToListAsync();

        ViewBag.Elections = elections;
        ViewBag.SelectedElection = selectedElection;

        var currentUserId = _userManager.GetUserId(User);
        ViewBag.AlreadyACandidate = currentUserId != null &&
            await _context.Candidates.AnyAsync(c => c.UserId == currentUserId);

        return View(candidates);
    }

    // GET: Candidates/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .FirstOrDefaultAsync(c => c.ID == id);
        if (candidate == null) return NotFound();

        await PopulateDetailsViewAsync(candidate);

        return View(candidate);
    }

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> ContactCandidate(CandidateContactForm contactForm)
    {
        var candidate = await _context.Candidates.FirstOrDefaultAsync(c => c.ID == contactForm.CandidateId);
        if (candidate == null) return NotFound();

        if (string.IsNullOrWhiteSpace(candidate.Email))
        {
            TempData["Error"] = "This candidate does not currently have an email contact option.";
            return RedirectToAction(nameof(Details), new { id = candidate.ID });
        }

        if (!ModelState.IsValid)
        {
            await PopulateDetailsViewAsync(candidate, contactForm);
            return View(nameof(Details), candidate);
        }

        await _emailService.SendCandidateContactMessageAsync(
            candidate.Name,
            candidate.Email,
            contactForm.SenderName,
            contactForm.SenderEmail,
            contactForm.Subject,
            contactForm.Message);

        TempData["Success"] = $"Your message has been sent to {candidate.Name}.";
        return RedirectToAction(nameof(Details), new { id = candidate.ID });
    }

    // GET: Candidates/Register — open to anyone, including anonymous visitors
    [AllowAnonymous]
    public async Task<IActionResult> Register()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentElection = await _context.Elections
            .SingleOrDefaultAsync(e => e.IsCurrent && e.PollingDay >= today);
        var candidate = new Candidate
        {
            Name = User.Identity?.IsAuthenticated == true ? (User.Identity.Name ?? string.Empty) : string.Empty,
            Email = User.Identity?.IsAuthenticated == true ? (User.Identity.Name ?? string.Empty) : string.Empty,
            ElectionId = currentElection?.Id,
            ElectionYear = currentElection?.PollingDay.Year ?? Candidate.DefaultElectionYear
        };
        await PopulateElectionOptionsAsync(candidate.ElectionId, upcomingOnly: true);
        return View(candidate);
    }

    // POST: Candidates/Register
    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> Register(Candidate candidate)
    {
        ModelState.Remove("UserId"); // set by controller, not the form
        ModelState.Remove("Ward");   // set by admin later
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var election = await _context.Elections
            .SingleOrDefaultAsync(e => e.Id == candidate.ElectionId && e.PollingDay >= today);
        if (election is null)
            ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an upcoming election.");
        else
            candidate.ElectionYear = election.PollingDay.Year;
        ValidateRequiredCandidateContactDetails(candidate);
        if (!ModelState.IsValid)
        {
            await PopulateElectionOptionsAsync(candidate.ElectionId, upcomingOnly: true);
            return View(candidate);
        }

        if (candidate.PhotoFile != null)
            candidate.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        candidate.IsActive = false;
        candidate.UserId = _userManager.GetUserId(User);
        _context.Add(candidate);
        await _context.SaveChangesAsync();

        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            if (!await _userManager.IsInRoleAsync(user, "Member"))
                await _userManager.AddToRoleAsync(user, "Member");
            if (!await _userManager.IsInRoleAsync(user, "Candidate"))
                await _userManager.AddToRoleAsync(user, "Candidate");
        }

        var candidateDetailsUrl = GetCandidateDetailsUrl(candidate.ID);
        await _emailService.SendCandidateSignupNotificationAsync(
            candidate.Name,
            candidate.Email,
            candidate.ElectionYear,
            candidate.ReasonForStanding,
            candidateDetailsUrl,
            await GetCandidateSelectionTeamEmailAddressesAsync());

        return RedirectToAction(nameof(Details), new { id = candidate.ID });
    }

    // GET: Candidates/RegisterCurrent — simplified form for candidates in the current election
    [AllowAnonymous]
    public async Task<IActionResult> RegisterCurrent()
    {
        var election = await _context.Elections.SingleOrDefaultAsync(e => e.IsCurrent);
        if (election is null)
        {
            TempData["Error"] = "There is no current election available for registration.";
            return RedirectToAction(nameof(Register));
        }

        ViewBag.CurrentElection = election;
        var candidate = new Candidate
        {
            ElectionId = election.Id,
            ElectionYear = election.PollingDay.Year
        };
        return View(candidate);
    }

    // POST: Candidates/RegisterCurrent
    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> RegisterCurrent(Candidate candidate)
    {
        ModelState.Remove("UserId");
        ModelState.Remove("Ward");
        var election = await _context.Elections.SingleOrDefaultAsync(e => e.IsCurrent);
        if (election is null)
        {
            TempData["Error"] = "There is no current election available for registration.";
            return RedirectToAction(nameof(Register));
        }

        ModelState.Remove(nameof(Candidate.ElectionId));
        candidate.ElectionId = election.Id;
        candidate.ElectionYear = election.PollingDay.Year;
        ValidateRequiredCandidateContactDetails(candidate, validateEligibility: false, requireSelectionDetails: false);
        if (!ModelState.IsValid) return View(candidate);

        if (candidate.PhotoFile != null)
            candidate.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        candidate.IsActive = false;
        candidate.UserId = _userManager.GetUserId(User);
        _context.Add(candidate);
        await _context.SaveChangesAsync();

        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            if (!await _userManager.IsInRoleAsync(user, "Member"))
                await _userManager.AddToRoleAsync(user, "Member");
            if (!await _userManager.IsInRoleAsync(user, "Candidate"))
                await _userManager.AddToRoleAsync(user, "Candidate");
        }

        var candidateDetailsUrl = GetCandidateDetailsUrl(candidate.ID);
        await _emailService.SendCandidateSignupNotificationAsync(
            candidate.Name,
            candidate.Email,
            candidate.ElectionYear,
            candidate.ReasonForStanding,
            candidateDetailsUrl,
            await GetCandidateSelectionTeamEmailAddressesAsync());

        return RedirectToAction(nameof(Details), new { id = candidate.ID });
    }

    // GET: Candidates/RegisterParliamentary — open to anyone, including anonymous visitors
    [AllowAnonymous]
    public async Task<IActionResult> RegisterParliamentary()
    {
        var candidate = new Candidate
        {
            Name = User.Identity?.IsAuthenticated == true ? (User.Identity.Name ?? string.Empty) : string.Empty,
            Email = User.Identity?.IsAuthenticated == true ? (User.Identity.Name ?? string.Empty) : string.Empty
        };
        await PopulateParliamentaryElectionOptionsAsync();
        return View(candidate);
    }

    // POST: Candidates/RegisterParliamentary
    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> RegisterParliamentary(Candidate candidate)
    {
        ModelState.Remove(nameof(Candidate.UserId));

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var election = candidate.ElectionId is null
            ? null
            : await _context.Elections.SingleOrDefaultAsync(e =>
                e.Id == candidate.ElectionId && e.PollingDay >= today);

        if (election is null || !election.IsParliamentary)
            ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an upcoming parliamentary election.");
        else
            candidate.ElectionYear = election.PollingDay.Year;

        AddRequiredFieldError(candidate.Email, nameof(Candidate.Email), "Email is required.");
        AddRequiredFieldError(candidate.Phone, nameof(Candidate.Phone), "Phone number is required.");
        AddRequiredFieldError(candidate.Constituency, nameof(Candidate.Constituency), "Parliamentary constituency is required.");
        AddRequiredFieldError(candidate.ReasonForStanding, nameof(Candidate.ReasonForStanding), "Candidate statement is required.");

        if (!ModelState.IsValid)
        {
            await PopulateParliamentaryElectionOptionsAsync(candidate.ElectionId);
            return View(candidate);
        }

        if (candidate.PhotoFile != null)
            candidate.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        candidate.IsActive = false;
        candidate.UserId = _userManager.GetUserId(User);
        _context.Add(candidate);
        await _context.SaveChangesAsync();

        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            if (!await _userManager.IsInRoleAsync(user, "Member"))
                await _userManager.AddToRoleAsync(user, "Member");
            if (!await _userManager.IsInRoleAsync(user, "Candidate"))
                await _userManager.AddToRoleAsync(user, "Candidate");
        }

        var candidateDetailsUrl = GetCandidateDetailsUrl(candidate.ID);
        await _emailService.SendCandidateSignupNotificationAsync(
            candidate.Name,
            candidate.Email,
            candidate.ElectionYear,
            candidate.ReasonForStanding,
            candidateDetailsUrl,
            await GetCandidateSelectionTeamEmailAddressesAsync());

        return RedirectToAction(nameof(Details), new { id = candidate.ID });
    }

    // GET: Candidates/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var members = await _userManager.GetUsersInRoleAsync("Member");
        ViewBag.Members = members.OrderBy(u => u.UserName)
            .Select(u => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(u.UserName, u.Id))
            .ToList();
        await PopulateElectionOptionsAsync();
        return View(new Candidate());
    }

    // POST: Candidates/Create
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Candidate candidate)
    {
        if (candidate.ElectionId is null)
        {
            ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
        }
        else
        {
            var election = await _context.Elections.FindAsync(candidate.ElectionId);
            if (election is null)
                ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
            else
                candidate.ElectionYear = election.PollingDay.Year;
        }

        if (!ModelState.IsValid)
        {
            var members = await _userManager.GetUsersInRoleAsync("Member");
            ViewBag.Members = members.OrderBy(u => u.UserName)
                .Select(u => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(u.UserName, u.Id))
                .ToList();
            await PopulateElectionOptionsAsync(candidate.ElectionId);
            return View(candidate);
        }

        if (candidate.PhotoFile != null)
            candidate.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        _context.Add(candidate);
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(candidate.UserId ?? string.Empty);
        if (user != null)
        {
            if (!await _userManager.IsInRoleAsync(user, "Member"))
                await _userManager.AddToRoleAsync(user, "Member");
            if (!await _userManager.IsInRoleAsync(user, "Candidate"))
                await _userManager.AddToRoleAsync(user, "Candidate");
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Candidates/Edit/5
    [Authorize(Roles = "Admin,Member,Candidate")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var candidate = await _context.Candidates.FindAsync(id);
        if (candidate == null) return NotFound();

        var currentUserId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && candidate.UserId != currentUserId)
            return Forbid();

        if (User.IsInRole("Admin"))
            await PopulateElectionOptionsAsync(candidate.ElectionId);

        return View(candidate);
    }

    // GET: Candidates/EditProfile/5 — admin screen for public-facing website info, non-member candidates only
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditProfile(int? id)
    {
        if (id == null) return NotFound();
        var candidate = await _context.Candidates.FindAsync(id);
        if (candidate == null) return NotFound();
        if (candidate.UserId != null) return RedirectToAction(nameof(Edit), new { id });
        await PopulateElectionOptionsAsync(candidate.ElectionId);
        return View(candidate);
    }

    // POST: Candidates/EditProfile/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditProfile(int id, Candidate candidate)
    {
        if (id != candidate.ID) return NotFound();
        var existing = await _context.Candidates.FindAsync(id);
        if (existing == null) return NotFound();
        if (existing.UserId != null) return RedirectToAction(nameof(Edit), new { id });

        ModelState.Remove("UserId");
        ModelState.Remove("Ward");
        if (!ModelState.IsValid)
        {
            await PopulateElectionOptionsAsync(candidate.ElectionId);
            return View(candidate);
        }

        existing.Name = candidate.Name;
        existing.Ward = candidate.Ward;
        existing.Constituency = candidate.Constituency;
        if (candidate.ElectionId is null)
        {
            ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
            await PopulateElectionOptionsAsync(candidate.ElectionId);
            return View(candidate);
        }
        else
        {
            var election = await _context.Elections.FindAsync(candidate.ElectionId);
            if (election is null)
            {
                ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
                await PopulateElectionOptionsAsync(candidate.ElectionId);
                return View(candidate);
            }
            existing.ElectionId = election.Id;
            existing.ElectionYear = election.PollingDay.Year;
        }
        existing.Bio = candidate.Bio;
        existing.CampaignPriorities = candidate.CampaignPriorities;
        existing.Email = candidate.Email;
        existing.ShowEmail = candidate.ShowEmail;
        existing.AllowMembersToViewEmail = candidate.AllowMembersToViewEmail;
        existing.AllowMembersToViewPhone = candidate.AllowMembersToViewPhone;
        existing.AllowMembersToViewAddress = candidate.AllowMembersToViewAddress;
        existing.Bluesky = candidate.Bluesky;
        existing.Mastodon = candidate.Mastodon;
        existing.Instagram = candidate.Instagram;
        existing.Facebook = candidate.Facebook;
        existing.IsActive = candidate.IsActive;
        existing.IsLeadCandidate = candidate.IsLeadCandidate;

        if (candidate.PhotoFile != null)
            existing.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        await _context.SaveChangesAsync();

        // Return to AdminIndex so admin can quickly move to the next candidate
        return RedirectToAction(nameof(AdminIndex));
    }

    // POST: Candidates/Edit/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Member,Candidate")]
    public async Task<IActionResult> Edit(int id, Candidate candidate)
    {
        if (id != candidate.ID) return NotFound();

        var existing = await _context.Candidates.FirstOrDefaultAsync(c => c.ID == id);
        if (existing == null) return NotFound();

        var currentUserId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && existing.UserId != currentUserId)
            return Forbid();

        // Always preserve UserId from DB — never trust posted value
        candidate.UserId = existing.UserId;

        if (!ModelState.IsValid)
        {
            if (User.IsInRole("Admin"))
                await PopulateElectionOptionsAsync(candidate.ElectionId);
            return View(candidate);
        }

        existing.Name = candidate.Name;
        existing.Bio = candidate.Bio;
        existing.CampaignPriorities = candidate.CampaignPriorities;
        existing.Email = candidate.Email;
        existing.Bluesky = candidate.Bluesky;
        existing.Mastodon = candidate.Mastodon;
        existing.Instagram = candidate.Instagram;
        existing.Facebook = candidate.Facebook;
        existing.IsActive = candidate.IsActive;
        existing.IsLeadCandidate = candidate.IsLeadCandidate;

        if (User.IsInRole("Admin"))
        {
            existing.ElectionId = candidate.ElectionId;
            if (candidate.ElectionId is null)
            {
                ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
                await PopulateElectionOptionsAsync(candidate.ElectionId);
                return View(candidate);
            }
            else
            {
                var election = await _context.Elections.FindAsync(candidate.ElectionId);
                if (election is null)
                {
                    ModelState.AddModelError(nameof(Candidate.ElectionId), "Select an available election.");
                    await PopulateElectionOptionsAsync(candidate.ElectionId);
                    return View(candidate);
                }
                existing.ElectionYear = election.PollingDay.Year;
            }
            existing.Ward = candidate.Ward;
            existing.Constituency = candidate.Constituency;
            existing.HomeWard = candidate.HomeWard;
            existing.Phone = candidate.Phone;
            existing.Address = candidate.Address;
            existing.ReasonForStanding = candidate.ReasonForStanding;
            existing.CannotServeAsCouncillor = candidate.CannotServeAsCouncillor;
            existing.WardFlexibility = candidate.WardFlexibility;
            existing.EligibilityElectorAddress = candidate.EligibilityElectorAddress;
            existing.EligibilityResidentialAddress = candidate.EligibilityResidentialAddress;
            existing.EligibilityWorkAddress = candidate.EligibilityWorkAddress;
            existing.EligibilityPropertyAddress = candidate.EligibilityPropertyAddress;
        }

        // Privacy flags can be set by the candidate themselves
        existing.ShowEmail = candidate.ShowEmail;
        existing.ShowPhone = candidate.ShowPhone;
        existing.ShowAddress = candidate.ShowAddress;
        existing.AllowMembersToViewEmail = candidate.AllowMembersToViewEmail;
        existing.AllowMembersToViewPhone = candidate.AllowMembersToViewPhone;
        existing.AllowMembersToViewAddress = candidate.AllowMembersToViewAddress;

        if (candidate.PhotoFile != null)
            existing.PhotoUrl = await _blobStorage.UploadAsync(candidate.PhotoFile, "candidate-photos");

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Candidates/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var candidate = await _context.Candidates
            .Include(c => c.Election)
            .FirstOrDefaultAsync(c => c.ID == id);
        if (candidate == null) return NotFound();
        return View(candidate);
    }

    // POST: Candidates/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var candidate = await _context.Candidates.FindAsync(id);
        if (candidate != null)
        {
            var user = await _userManager.FindByIdAsync(candidate.UserId ?? string.Empty);
            if (user != null && await _userManager.IsInRoleAsync(user, "Candidate"))
                await _userManager.RemoveFromRoleAsync(user, "Candidate");

            _context.Candidates.Remove(candidate);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private bool CanViewMemberRestrictedField(bool memberAccessAllowed, string? candidateUserId, string? currentUserId)
    {
        if (currentUserId == null) return false;

        return User.IsInRole("Admin") ||
               User.IsInRole(CandidateSelectionTeamRole) ||
               currentUserId == candidateUserId ||
               (User.IsInRole("Member") && memberAccessAllowed);
    }

    private async Task PopulateDetailsViewAsync(Candidate candidate, CandidateContactForm? contactForm = null)
    {
        ViewBag.ElectionResults = await _context.ElectionResults
            .Include(r => r.Election)
            .Where(r => r.CandidateId == candidate.ID)
            .OrderByDescending(r => r.Election!.PollingDay)
            .ToListAsync();

        var currentUserId = _userManager.GetUserId(User);
        ViewBag.IsOwner = currentUserId != null && currentUserId == candidate.UserId;
        ViewBag.CanViewRestrictedEmail = CanViewMemberRestrictedField(candidate.AllowMembersToViewEmail, candidate.UserId, currentUserId);
        ViewBag.CanViewRestrictedPhone = CanViewMemberRestrictedField(candidate.AllowMembersToViewPhone, candidate.UserId, currentUserId);
        ViewBag.CanViewRestrictedAddress = CanViewMemberRestrictedField(candidate.AllowMembersToViewAddress, candidate.UserId, currentUserId);
        ViewBag.CanViewCandidateSelectionInfo = currentUserId != null && CanViewMemberRestrictedField(false, candidate.UserId, currentUserId);
        ViewBag.ContactForm = contactForm ?? await BuildDefaultContactFormAsync(candidate.ID);
    }

    private async Task<CandidateContactForm> BuildDefaultContactFormAsync(int candidateId)
    {
        var contactForm = new CandidateContactForm
        {
            CandidateId = candidateId
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                contactForm.SenderName = user.UserName ?? string.Empty;
                contactForm.SenderEmail = user.Email ?? string.Empty;
            }
        }

        return contactForm;
    }

    private string GetCandidateDetailsUrl(int candidateId)
    {
        return Url.Action(nameof(Details), "Candidates", new { id = candidateId }, Request.Scheme)
            ?? throw new InvalidOperationException("Could not generate the candidate details URL.");
    }

    private void ValidateRequiredCandidateContactDetails(
        Candidate candidate,
        bool validateEligibility = true,
        bool requireSelectionDetails = true)
    {
        AddRequiredFieldError(candidate.Email, nameof(Candidate.Email), "Email is required.");
        AddRequiredFieldError(candidate.Phone, nameof(Candidate.Phone), "Phone number is required.");
        AddRequiredFieldError(candidate.HomeWard, nameof(Candidate.HomeWard), "Home ward is required.");

        if (requireSelectionDetails)
        {
            AddRequiredFieldError(candidate.ReasonForStanding, nameof(Candidate.ReasonForStanding), "Why you want to be a candidate is required.");
            AddRequiredFieldError(candidate.WardFlexibility, nameof(Candidate.WardFlexibility), "Tell us about your flexibility to stand elsewhere in Milton Keynes.");
        }

        if (!validateEligibility)
            return;

        AddConfirmationError(candidate.EligibilityAgeConfirmed, nameof(Candidate.EligibilityAgeConfirmed), "Confirm that you are at least 18 years old.");
        AddConfirmationError(candidate.EligibilityNationalityConfirmed, nameof(Candidate.EligibilityNationalityConfirmed), "Confirm that you meet the nationality requirement.");
        AddConfirmationError(candidate.EligibilityConnectionConfirmed, nameof(Candidate.EligibilityConnectionConfirmed), "Confirm that you meet a connection criterion.");
        AddConfirmationError(candidate.EligibilityDisqualificationConfirmed, nameof(Candidate.EligibilityDisqualificationConfirmed), "Confirm that you are not disqualified from standing.");
    }

    private void AddRequiredFieldError(string? value, string fieldName, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
            ModelState.AddModelError(fieldName, message);
    }

    private void AddConfirmationError(bool confirmed, string fieldName, string message)
    {
        if (!confirmed)
            ModelState.AddModelError(fieldName, message);
    }

    private async Task PopulateElectionOptionsAsync(int? selectedElectionId = null, bool upcomingOnly = false)
    {
        var electionsQuery = _context.Elections.AsQueryable();
        if (upcomingOnly)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            electionsQuery = electionsQuery.Where(e => e.PollingDay >= today);
        }

        var elections = await electionsQuery.OrderByDescending(e => e.PollingDay).ToListAsync();
        var options = elections.Select(e => new { e.Id, Display = $"{e.Name} ({e.PollingDay:dd/MM/yyyy})" });
        ViewBag.ElectionId = new SelectList(options, "Id", "Display", selectedElectionId);
    }

    private async Task PopulateParliamentaryElectionOptionsAsync(int? selectedElectionId = null)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var elections = await _context.Elections
            .Where(e => e.PollingDay >= today)
            .OrderByDescending(e => e.PollingDay)
            .ToListAsync();
        var options = elections
            .Where(e => e.IsParliamentary)
            .Select(e => new { e.Id, Display = $"{e.Name} ({e.PollingDay:dd/MM/yyyy})" });
        ViewBag.ElectionId = new SelectList(options, "Id", "Display", selectedElectionId);
    }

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

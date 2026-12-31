using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Extensions;
using GreensLocalPartyWebsite.Data;

namespace GreensLocalPartyWebsite.Controllers
{
    public class EventsController : Controller
    {
        private static readonly IReadOnlyList<string> AvailableRoleNames =
        [
            "Admin",
            "Member",
            "Candidate",
            "CandidateSelectionTeam"
        ];

        private readonly GreensLocalPartyWebsiteContext _context;

        public EventsController(GreensLocalPartyWebsiteContext context)
        {
            _context = context;
        }

        // GET: Events
        public async Task<IActionResult> Index()
        {
            var events = await _context.Events.ToListAsync();
            return View(events.Where(e => e.CanBeViewedBy(User)).ToList());
        }

        // GET: Events/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @event = await _context.Events
                .FirstOrDefaultAsync(m => m.ID == id);
            if (@event == null)
            {
                return NotFound();
            }

            if (!@event.CanBeViewedBy(User, includeUnlisted: true))
            {
                return NotFound();
            }

            return View(@event);
        }

        // GET: Events/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await PopulateRoleOptionsAsync();
            return View();
        }

        // POST: Events/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("ID,Title,BookedFor,BookedUntil,Location,Image,ImageType,ImageFile,Description,ShortDescription,Visibility,SelectedRoleNames")] Event @event)
        {
            var availableRoles = await GetAvailableRoleNamesAsync();
            NormalizeVisibility(@event);
            ValidateSelectedRoles(@event, availableRoles);

            if (@event.Visibility == EventVisibility.Restricted && @event.SelectedRoleNames.Count == 0)
            {
                ModelState.AddModelError(nameof(Event.SelectedRoleNames), "Select at least one role for a restricted event.");
            }

            if (ModelState.IsValid)
            {
                if (@event.ImageFile != null)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await @event.ImageFile.CopyToAsync(memoryStream);
                        @event.Image = memoryStream.ToArray(); // Convert file to byte[]
                        @event.ImageType = @event.ImageFile.ContentType; // Store MIME type
                    }
                }

                @event.CreatedOn = DateTime.Now;

                _context.Add(@event);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateRoleOptions(availableRoles, @event.SelectedRoleNames);
            return View(@event);
        }


        // GET: Events/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @event = await _context.Events.FindAsync(id);
            if (@event == null)
            {
                return NotFound();
            }

            @event.SelectedRoleNames = @event.GetAllowedRoleNames().ToList();
            await PopulateRoleOptionsAsync(@event.SelectedRoleNames);
            return View(@event);
        }

        // POST: Events/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("ID,Title,BookedFor,BookedUntil,Location,Description,ShortDescription,Visibility,SelectedRoleNames")] Event @event, IFormFile? ImageFile)
        {
            if (id != @event.ID)
            {
                return NotFound();
            }

            var availableRoles = await GetAvailableRoleNamesAsync();
            NormalizeVisibility(@event);
            ValidateSelectedRoles(@event, availableRoles);

            if (@event.Visibility == EventVisibility.Restricted && @event.SelectedRoleNames.Count == 0)
            {
                ModelState.AddModelError(nameof(Event.SelectedRoleNames), "Select at least one role for a restricted event.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingEvent = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.ID == id);
                    if (existingEvent == null)
                    {
                        return NotFound();
                    }

                    // If a new image is uploaded, process it; otherwise, keep the old image
                    if (ImageFile != null)
                    {
                        using (var memoryStream = new MemoryStream())
                        {
                            await ImageFile.CopyToAsync(memoryStream);
                            @event.Image = memoryStream.ToArray(); // Convert file to byte[]
                            @event.ImageType = ImageFile.ContentType; // Store MIME type
                        }
                    }
                    else
                    {
                        // Keep existing image if no new file is uploaded
                        @event.Image = existingEvent.Image;
                        @event.ImageType = existingEvent.ImageType;
                    }

                    @event.CreatedOn = existingEvent.CreatedOn;

                    _context.Update(@event);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EventExists(@event.ID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            PopulateRoleOptions(availableRoles, @event.SelectedRoleNames);
            return View(@event);
        }


        // GET: Events/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @event = await _context.Events
                .FirstOrDefaultAsync(m => m.ID == id);
            if (@event == null)
            {
                return NotFound();
            }

            return View(@event);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event != null)
            {
                _context.Events.Remove(@event);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EventExists(int id)
        {
            return _context.Events.Any(e => e.ID == id);
        }

        private void NormalizeVisibility(Event @event)
        {
            var normalizedRoles = @event.SelectedRoleNames
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Select(role => role.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
                .ToList();

            @event.SelectedRoleNames = normalizedRoles;
            @event.AllowedRoles = @event.Visibility == EventVisibility.Restricted
                ? string.Join('\n', normalizedRoles)
                : null;
        }

        private async Task PopulateRoleOptionsAsync(IEnumerable<string>? selectedRoles = null)
        {
            var roles = await GetAvailableRoleNamesAsync();
            PopulateRoleOptions(roles, selectedRoles);
        }

        private void PopulateRoleOptions(IEnumerable<string> roles, IEnumerable<string>? selectedRoles = null)
        {
            var selectedSet = new HashSet<string>(selectedRoles ?? [], StringComparer.OrdinalIgnoreCase);
            ViewBag.AvailableRoles = roles
                .Select(role => new SelectListItem(role, role, selectedSet.Contains(role)))
                .ToList();
        }

        private async Task<List<string>> GetAvailableRoleNamesAsync()
        {
            return await Task.FromResult(
                AvailableRoleNames.OrderBy(role => role, StringComparer.OrdinalIgnoreCase).ToList());
        }

        private void ValidateSelectedRoles(Event @event, IReadOnlyCollection<string> availableRoles)
        {
            var invalidRoles = @event.SelectedRoleNames
                .Where(role => !availableRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (invalidRoles.Count > 0)
            {
                ModelState.AddModelError(nameof(Event.SelectedRoleNames), $"Unknown role selection: {string.Join(", ", invalidRoles)}.");
            }
        }
    }
}

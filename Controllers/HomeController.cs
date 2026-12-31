using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Extensions;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers
{
    public class HomeController : Controller
    {
        private readonly GreensLocalPartyWebsiteContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;

        public HomeController(
            ILogger<HomeController> logger,
            GreensLocalPartyWebsiteContext context,
            IEmailService emailService,
            UserManager<GreensLocalPartyWebsiteUser> userManager)
        {
            _logger = logger;
            _context = context;
            _emailService = emailService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var events = await _context.Events.ToListAsync();
            ViewBag.SiteContent = await _context.SiteContents
                .SingleOrDefaultAsync(content => content.Key == "home" && content.IsPublished);

            return View(new HomeViewModel
            {
                Events = events.Where(e => e.CanBeViewedBy(User)).ToList(),
                News = await _context.News.ToListAsync()
            });
        }

        public IActionResult Candidates()
        {
            return View();
        }

        public IActionResult Policies()
        {
            ViewBag.SiteContent = _context.SiteContents
                .SingleOrDefault(content => content.Key == "policies" && content.IsPublished);
            return View();
        }

        public async Task<IActionResult> Committee()
        {
            var members = await _context.CommitteeMembers
                .Where(m => m.IsActive)
                .Include(m => m.LinkedUser)
                .OrderBy(m => m.SortOrder)
                .ThenBy(m => m.Name)
                .ToListAsync();

            if (User.Identity?.IsAuthenticated == true)
            {
                var linkedUserRoles = new Dictionary<int, IList<string>>();
                foreach (var member in members.Where(m => m.LinkedUser != null))
                {
                    linkedUserRoles[member.ID] = await _userManager.GetRolesAsync(member.LinkedUser!);
                }
                ViewBag.LinkedUserRoles = linkedUserRoles;
            }

            return View(members);
        }

        public async Task<IActionResult> Contact()
        {
            await PopulateContactMembersAsync();
            return View(new ContactForm());
        }

        [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
        public async Task<IActionResult> Contact(ContactForm contactForm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateContactMembersAsync();
                return View(contactForm);
            }

            await _emailService.SendWebsiteContactMessageAsync(
                contactForm.SenderName,
                contactForm.SenderEmail,
                contactForm.Subject,
                contactForm.Message);

            TempData["Success"] = "Thank you. Your message has been sent.";
            return RedirectToAction(nameof(Contact));
        }

        public async Task<IActionResult> Volunteer()
        {
            ViewBag.SiteContent = await _context.SiteContents
                .SingleOrDefaultAsync(content => content.Key == "volunteer" && content.IsPublished);
            return View();
        }

        public async Task<IActionResult> Donate()
        {
            ViewBag.SiteContent = await _context.SiteContents
                .SingleOrDefaultAsync(content => content.Key == "donate" && content.IsPublished);
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        private async Task PopulateContactMembersAsync()
        {
            ViewBag.ContactMembers = await _context.CommitteeMembers
                .Where(m => m.IsActive && (m.Roles.Contains("Membership") || m.Roles.Contains("Press")))
                .OrderBy(m => m.SortOrder)
                .ToListAsync();
        }

        private async Task<IActionResult> ReturnContactDeliveryFailureAsync(ContactForm contactForm, Exception exception)
        {
            _logger.LogError(exception, "Unable to send website contact form email.");
            ModelState.AddModelError(string.Empty, "We could not send your message. Please try again later.");
            await PopulateContactMembersAsync();
            return View(nameof(Contact), contactForm);
        }

        [HttpGet("/Wolverton")]
        public IActionResult Wolverton()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

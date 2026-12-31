using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Controllers;

public class JoinController : Controller
{
    private readonly UserManager<GreensLocalPartyWebsiteUser> _userManager;
    private readonly SignInManager<GreensLocalPartyWebsiteUser> _signInManager;
    private readonly string _inviteCode;

    public JoinController(
        UserManager<GreensLocalPartyWebsiteUser> userManager,
        SignInManager<GreensLocalPartyWebsiteUser> signInManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _inviteCode = configuration.GetConnectionString("MemberSignupInviteCode") ?? string.Empty;
    }

    // GET: /join?code=XXXX
    [HttpGet("/join")]
    public IActionResult Index(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code != _inviteCode)
            return NotFound();

        ViewBag.Code = code;
        return View(new JoinViewModel());
    }

    // POST: /join?code=XXXX
    [HttpPost("/join")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string? code, JoinViewModel model)
    {
        if (string.IsNullOrWhiteSpace(code) || code != _inviteCode)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.Code = code;
            return View(model);
        }

        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email address already exists.");
            ViewBag.Code = code;
            return View(model);
        }

        var user = new GreensLocalPartyWebsiteUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            Name = model.Name,
            SignedUpAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            ViewBag.Code = code;
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Member");

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction(nameof(ThankYou));
    }

    [HttpGet("/join/thank-you")]
    public IActionResult ThankYou() => View();
}

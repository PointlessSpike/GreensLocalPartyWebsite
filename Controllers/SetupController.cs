using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[AllowAnonymous]
public sealed class SetupController(
    LocalPartyDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    SignInManager<ApplicationUser> signInManager,
    IConfiguration configuration,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (await IsConfiguredAsync())
            return RedirectToAction("Index", "Home");

        return View(new SetupViewModel
        {
            SetupToken = Request.Query["token"].ToString(),
            PartyName = "Local Green Party",
            ShortName = "Green Party",
            WebsiteDescription = "A local Green Party organisation working for a fairer, healthier and more sustainable community."
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SetupViewModel model)
    {
        if (await IsConfiguredAsync())
            return RedirectToAction("Index", "Home");

        if (!IsSetupTokenValid(model.SetupToken))
        {
            ModelState.AddModelError(nameof(model.SetupToken), "The setup token is missing or incorrect.");
        }

        if (!ModelState.IsValid)
            return View(model);

        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole("Admin"));
            if (!roleResult.Succeeded)
            {
                AddErrors(roleResult);
                return View(model);
            }
        }

        var administrator = new ApplicationUser
        {
            UserName = model.AdministratorEmail,
            Email = model.AdministratorEmail,
            EmailConfirmed = true
        };
        var userResult = await userManager.CreateAsync(administrator, model.Password);
        if (!userResult.Succeeded)
        {
            AddErrors(userResult);
            return View(model);
        }

        var roleAssignment = await userManager.AddToRoleAsync(administrator, "Admin");
        if (!roleAssignment.Succeeded)
        {
            AddErrors(roleAssignment);
            await userManager.DeleteAsync(administrator);
            return View(model);
        }

        db.SiteSettings.Add(new SiteSettings
        {
            PartyName = model.PartyName,
            ShortName = string.IsNullOrWhiteSpace(model.ShortName) ? model.PartyName : model.ShortName,
            PrimaryColour = model.PrimaryColour,
            SecondaryColour = model.SecondaryColour,
            ContactEmail = model.ContactEmail,
            ContactAddress = model.ContactAddress,
            WebsiteDescription = model.WebsiteDescription,
            IsConfigured = true
        });
        await db.SaveChangesAsync();

        await signInManager.SignInAsync(administrator, isPersistent: false);
        return RedirectToAction("Index", "Admin");
    }

    private async Task<bool> IsConfiguredAsync()
    {
        return await db.SiteSettings.AnyAsync(settings => settings.IsConfigured);
    }

    private bool IsSetupTokenValid(string? suppliedToken)
    {
        var configuredToken = configuration["Setup:Token"];
        if (environment.IsDevelopment() || environment.EnvironmentName == "Testing")
            return true;
        return !string.IsNullOrWhiteSpace(configuredToken) &&
               string.Equals(configuredToken, suppliedToken, StringComparison.Ordinal);
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}

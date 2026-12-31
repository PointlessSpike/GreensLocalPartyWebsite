using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using GreensLocalPartyWebsite.Authentication;

namespace GreensLocalPartyWebsite.Controllers;

public sealed class AccountController : Controller
{
    private readonly KeycloakAuthenticationOptions _keycloakOptions;

    public AccountController(IOptions<KeycloakAuthenticationOptions> keycloakOptions)
    {
        _keycloakOptions = keycloakOptions.Value;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = "/")
    {
        return Challenge(
            new AuthenticationProperties { RedirectUri = Url.IsLocalUrl(returnUrl) ? returnUrl : "/" },
            KeycloakAuthenticationDefaults.Scheme);
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        var authority = (string.IsNullOrWhiteSpace(_keycloakOptions.PublicAuthority)
            ? _keycloakOptions.Authority
            : _keycloakOptions.PublicAuthority).TrimEnd('/');
        var redirectUri = $"{Request.Scheme}://{Request.Host}/account/registration-complete";
        var registrationUrl = $"{authority}/protocol/openid-connect/registrations" +
            $"?client_id={Uri.EscapeDataString(_keycloakOptions.ClientId)}" +
            $"&response_type=code&scope=openid" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}";

        ViewBag.RegistrationUrl = registrationUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpGet("/account/registration-complete")]
    public IActionResult RegistrationComplete(string? error = null)
    {
        ViewBag.Error = error;
        return View();
    }

    [Authorize]
    public IActionResult Logout()
    {
        return SignOut(
            new AuthenticationProperties { RedirectUri = "/" },
            CookieAuthenticationDefaults.AuthenticationScheme,
            KeycloakAuthenticationDefaults.Scheme);
    }
}

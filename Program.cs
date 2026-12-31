using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using GreensLocalPartyWebsite.Areas.Identity.Data;
using GreensLocalPartyWebsite.Authentication;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.HealthChecks;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using PdfSharp.Fonts;
using GreensLocalPartyWebsite.Models;

var builder = WebApplication.CreateBuilder(args);
var ukCulture = CultureInfo.GetCultureInfo("en-GB");

CultureInfo.DefaultThreadCurrentCulture = ukCulture;
CultureInfo.DefaultThreadCurrentUICulture = ukCulture;
GlobalFontSettings.FontResolver ??= new PdfSharpFontResolver();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var connectionString = builder.Configuration.GetConnectionString("LocalParty")
    ?? "Data Source=data/localparty.db";
var keycloakOptions = builder.Configuration
    .GetSection(KeycloakAuthenticationDefaults.SectionName)
    .Get<KeycloakAuthenticationOptions>() ?? new KeycloakAuthenticationOptions();

builder.Services.AddDbContext<GreensLocalPartyWebsiteContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.Configure<KeycloakAuthenticationOptions>(
    builder.Configuration.GetSection(KeycloakAuthenticationDefaults.SectionName));
builder.Services.AddIdentityCore<GreensLocalPartyWebsiteUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<GreensLocalPartyWebsiteContext>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = KeycloakAuthenticationDefaults.Scheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/account/login";
    options.LogoutPath = "/account/logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
})
.AddOpenIdConnect(KeycloakAuthenticationDefaults.Scheme, options =>
{
    options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.Authority = keycloakOptions.Authority.TrimEnd('/');
    options.ClientId = keycloakOptions.ClientId;
    options.ClientSecret = keycloakOptions.ClientSecret;
    options.RequireHttpsMetadata = keycloakOptions.RequireHttpsMetadata;
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.UsePkce = true;
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = false;
    options.MapInboundClaims = false;
    options.TokenValidationParameters.ValidIssuer = keycloakOptions.PublicAuthority.TrimEnd('/');
    options.TokenValidationParameters.NameClaimType = "preferred_username";
    options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.Events = new OpenIdConnectEvents
    {
        OnTokenValidated = async context =>
        {
            if (context.Principal?.Identity is ClaimsIdentity identity)
            {
                foreach (var role in context.Principal.FindAll("roles"))
                    identity.AddClaim(new Claim(ClaimTypes.Role, role.Value));

                var realmAccess = context.Principal.FindFirst("realm_access")?.Value;
                if (!string.IsNullOrWhiteSpace(realmAccess))
                {
                    using var realmAccessJson = JsonDocument.Parse(realmAccess);
                    if (realmAccessJson.RootElement.TryGetProperty("roles", out var roles))
                    {
                        foreach (var role in roles.EnumerateArray())
                        {
                            var roleName = role.GetString();
                            if (!string.IsNullOrWhiteSpace(roleName))
                                identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                        }
                    }
                }

                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<GreensLocalPartyWebsiteUser>>();
                var roleManager = context.HttpContext.RequestServices
                    .GetRequiredService<RoleManager<IdentityRole>>();
                var keycloakUserId = identity.FindFirst("sub")?.Value;

                if (!string.IsNullOrWhiteSpace(keycloakUserId))
                {
                    var localUser = await userManager.FindByIdAsync(keycloakUserId);
                    var username = identity.FindFirst("preferred_username")?.Value
                        ?? identity.FindFirst(ClaimTypes.Name)?.Value
                        ?? keycloakUserId;
                    var email = identity.FindFirst("email")?.Value;

                    if (localUser == null)
                    {
                        localUser = new GreensLocalPartyWebsiteUser
                        {
                            Id = keycloakUserId,
                            UserName = username,
                            Email = email,
                            Name = username,
                            SignedUpAt = DateTime.UtcNow
                        };

                        var createResult = await userManager.CreateAsync(localUser);
                        if (!createResult.Succeeded)
                            throw new InvalidOperationException(
                                $"Could not provision Keycloak user: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
                    }

                    var roles = identity.FindAll(ClaimTypes.Role)
                        .Select(claim => claim.Value)
                        .Where(role => !string.IsNullOrWhiteSpace(role))
                        .Distinct(StringComparer.OrdinalIgnoreCase);

                    foreach (var role in roles)
                    {
                        if (!await roleManager.RoleExistsAsync(role))
                        {
                            var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                            if (!roleResult.Succeeded)
                                throw new InvalidOperationException(
                                    $"Could not provision role '{role}': {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
                        }

                        if (!await userManager.IsInRoleAsync(localUser, role))
                        {
                            var roleResult = await userManager.AddToRoleAsync(localUser, role);
                            if (!roleResult.Succeeded)
                                throw new InvalidOperationException(
                                    $"Could not assign role '{role}': {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
                        }
                    }
                }
            }

            return;
        },
        OnRedirectToIdentityProviderForSignOut = context =>
        {
            var idToken = context.HttpContext.User.FindFirstValue(KeycloakAuthenticationDefaults.IdTokenClaimType);
            if (!string.IsNullOrWhiteSpace(idToken))
                context.ProtocolMessage.IdTokenHint = idToken;

            RewriteBrowserFacingKeycloakUrl(context.ProtocolMessage, keycloakOptions.PublicAuthority);
            return Task.CompletedTask;
        },
        OnRedirectToIdentityProvider = context =>
        {
            RewriteBrowserFacingKeycloakUrl(context.ProtocolMessage, keycloakOptions.PublicAuthority);
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddSingleton<SitemapService>();
builder.Services.AddScoped<IBlobStorageService, LocalBlobStorageService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddHttpClient<INominationPackService, NominationPackService>();
builder.Services.AddHealthChecks().AddCheck<GreensDbHealthCheck>("database");

var app = builder.Build();

Directory.CreateDirectory("data");
Directory.CreateDirectory("storage");
Directory.CreateDirectory("data-protection-keys");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GreensLocalPartyWebsiteContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "SiteContents" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_SiteContents" PRIMARY KEY AUTOINCREMENT,
            "Key" TEXT NOT NULL,
            "Title" TEXT NOT NULL,
            "BodyHtml" TEXT NOT NULL,
            "IsPublished" INTEGER NOT NULL,
            "UpdatedAt" TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_SiteContents_Key"
            ON "SiteContents" ("Key");
        """);

    foreach (var content in new[]
    {
        new SiteContent { Key = "home", Title = "Welcome", BodyHtml = string.Empty },
        new SiteContent { Key = "policies", Title = "Policies", BodyHtml = string.Empty },
        new SiteContent
        {
            Key = "volunteer",
            Title = "Volunteer",
            BodyHtml = $"""
                <p>There are various ways you can get involved with {builder.Configuration["Party:Name"] ?? "Green Party"}. Feel free to contact us, or take a look at our events to see when we’re next out and about – we’re always happy to answer questions.</p>
                <p>One more Labour, Lib Dem or Conservative candidate won’t make a big difference, but a Green candidate could make the world of difference.</p>
                <p>We always welcome volunteers to help with our campaigning work. Could you help deliver our newsletters to your street, or go out with our campaign team and speak to local residents about their concerns?</p>
                <p>We are particularly keen to find more volunteers with fundraising experience or press, research and administrative skills. Whatever your level of experience and however much or little time you can give, we would love to hear from you.</p>
                """
        },
        new SiteContent
        {
            Key = "donate",
            Title = "Donate",
            BodyHtml = """
                <p>Add your donation instructions here, including any online payment link, bank details, cheque address, and legal information that applies to your party.</p>
                """
        }
    })
    {
        if (!await db.SiteContents.AnyAsync(existing => existing.Key == content.Key))
        {
            db.SiteContents.Add(content);
        }
    }

    await db.SaveChangesAsync();
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(ukCulture),
    SupportedCultures = [ukCulture],
    SupportedUICultures = [ukCulture]
});

var provider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
provider.Mappings[".geojson"] = "application/geo+json";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = provider });
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(app.Environment.ContentRootPath, "storage")),
    RequestPath = "/uploads",
    ContentTypeProvider = provider
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/healthz/live", () => Results.Ok(new { status = "Healthy" }));
app.MapHealthChecks("/healthz/ready");
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapGet("/sitemap.xml", (SitemapService sitemapService) =>
    Results.Text(sitemapService.GenerateSitemap(), "application/xml"));
app.MapRazorPages();

app.Run();

static void RewriteBrowserFacingKeycloakUrl(OpenIdConnectMessage message, string publicAuthority)
{
    if (string.IsNullOrWhiteSpace(publicAuthority) ||
        !Uri.TryCreate(publicAuthority.TrimEnd('/'), UriKind.Absolute, out var publicUri) ||
        !Uri.TryCreate(message.IssuerAddress, UriKind.Absolute, out var issuerUri))
    {
        return;
    }

    var builder = new UriBuilder(issuerUri)
    {
        Scheme = publicUri.Scheme,
        Host = publicUri.Host,
        Port = publicUri.IsDefaultPort ? -1 : publicUri.Port
    };
    var publicPath = publicUri.AbsolutePath.TrimEnd('/');
    var issuerPath = issuerUri.AbsolutePath;
    if (issuerPath.StartsWith(publicPath, StringComparison.OrdinalIgnoreCase))
    {
        builder.Path = issuerPath;
    }
    else
    {
        builder.Path = $"{publicPath}{issuerPath}";
    }

    message.IssuerAddress = builder.Uri.ToString();
}

public partial class Program;

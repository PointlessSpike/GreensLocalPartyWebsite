using GreensLocalPartyWebsite.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/messages")]
public sealed class AdminContactMessagesController(LocalPartyDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() =>
        View(await db.ContactMessages.OrderByDescending(message => message.ReceivedAt).ToListAsync());
}

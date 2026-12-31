using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;

namespace GreensLocalPartyWebsite.Controllers
{
    public class ReportsController : Controller
    {
        private readonly GreensLocalPartyWebsiteContext _context;

        public ReportsController(GreensLocalPartyWebsiteContext context)
        {
            _context = context;
        }

        // GET: Events
        public async Task<IActionResult> Index()
        {
            return View(await _context.Reports.ToListAsync());
        }

        // GET: Events/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @report = await _context.Reports
                .FirstOrDefaultAsync(m => m.ID == id);
            if (@report == null)
            {
                return NotFound();
            }

            return View(@report);
        }

        // GET: Events/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Events/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("ID,CreatedOn,Title,Image,ImageType,ImageFile,Description,ShortDescription")] Report @report)
        {
            if (ModelState.IsValid)
            {
                if (@report.ImageFile != null)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await @report.ImageFile.CopyToAsync(memoryStream);
                        @report.Image = memoryStream.ToArray(); // Convert file to byte[]
                        @report.ImageType = @report.ImageFile.ContentType; // Store MIME type
                    }
                }

                _context.Add(@report);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(@report);
        }


        // GET: Events/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @report = await _context.Reports.FindAsync(id);
            if (@report == null)
            {
                return NotFound();
            }
            return View(@report);
        }

        // POST: Events/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("ID,CreatedOn,Title,BookedFor,BookedUntil,Location,Description,ShortDescription")] Report @report, IFormFile? ImageFile)
        {
            if (id != @report.ID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingEvent = await _context.Reports.AsNoTracking().FirstOrDefaultAsync(e => e.ID == id);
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
                            @report.Image = memoryStream.ToArray(); // Convert file to byte[]
                            @report.ImageType = ImageFile.ContentType; // Store MIME type
                        }
                    }
                    else
                    {
                        // Keep existing image if no new file is uploaded
                        @report.Image = existingEvent.Image;
                        @report.ImageType = existingEvent.ImageType;
                    }

                    _context.Update(@report);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ReportExists(@report.ID))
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
            return View(@report);
        }


        // GET: Events/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @report = await _context.Reports
                .FirstOrDefaultAsync(m => m.ID == id);
            if (@report == null)
            {
                return NotFound();
            }

            return View(@report);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var @report = await _context.Reports.FindAsync(id);
            if (@report != null)
            {
                _context.Reports.Remove(@report);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ReportExists(int id)
        {
            return _context.Events.Any(e => e.ID == id);
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.IServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GreensLocalPartyWebsite.Controllers
{
    public class NewsController : Controller
    {
        private readonly GreensLocalPartyWebsiteContext _context;
        private readonly IBlobStorageService _blobStorage;

        public NewsController(
            GreensLocalPartyWebsiteContext context,
            IBlobStorageService blobStorage)
        {
            _context = context;
            _blobStorage = blobStorage;
        }

        // GET: News
        public async Task<IActionResult> Index()
        {
            return View(await _context.News.ToListAsync());
        }

        // GET: News/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News
                .FirstOrDefaultAsync(m => m.ID == id);
            if (news == null)
            {
                return NotFound();
            }

            return View(news);
        }

        // GET: News/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: News/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(News news)
        {
            if (!ModelState.IsValid)
                return View(news);

            if (news.ImageFile != null)
            {
                news.ImageUrl = await _blobStorage.UploadAsync(
                    news.ImageFile, "news-images");
            }

            if (news.CoverImageFile != null)
            {
                news.CoverImageUrl = await _blobStorage.UploadAsync(
                    news.CoverImageFile, "news-cover-images");
            }

            _context.Add(news);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: News/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News.FindAsync(id);
            if (news == null)
            {
                return NotFound();
            }
            return View(news);
        }

        // POST: News/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, News news)
        {
            if (id != news.ID)
                return NotFound();

            var existing = await _context.News.FirstOrDefaultAsync(n => n.ID == id);
            if (existing == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(news);

            existing.Title = news.Title;
            existing.Description = news.Description;
            existing.ShortDescription = news.ShortDescription;

            if (news.ImageFile != null)
            {
                existing.ImageUrl = await _blobStorage.UploadAsync(
                    news.ImageFile, "news-images");
            }

            if (news.CoverImageFile != null)
            {
                existing.CoverImageUrl = await _blobStorage.UploadAsync(
                    news.CoverImageFile, "news-cover-images");
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: News/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News
                .FirstOrDefaultAsync(m => m.ID == id);
            if (news == null)
            {
                return NotFound();
            }

            return View(news);
        }

        // POST: News/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var news = await _context.News.FindAsync(id);
            if (news != null)
            {
                _context.News.Remove(news);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool NewsExists(int id)
        {
            return _context.News.Any(e => e.ID == id);
        }
    }
}

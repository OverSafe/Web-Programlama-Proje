using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .ToListAsync();
            return View(veterinerler);
        }

        public IActionResult Create()
        {
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Veteriner veteriner)
        {
            if (ModelState.IsValid)
            {
                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null) return NotFound();
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Veteriner veteriner)
        {
            if (id != veteriner.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}

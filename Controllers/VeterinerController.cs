using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .ToListAsync();
            return View(veterinerler);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad");
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Veteriner veteriner, int[] seciliHizmetIds, string? hesapEmail, string? hesapSifre)
        {
            if (ModelState.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(hesapEmail) && !string.IsNullOrWhiteSpace(hesapSifre))
                {
                    var mevcutKullanici = await _userManager.FindByEmailAsync(hesapEmail);
                    if (mevcutKullanici != null)
                    {
                        ModelState.AddModelError("", "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var.");
                        ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
                        ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
                        return View(veteriner);
                    }

                    var user = new IdentityUser { UserName = hesapEmail, Email = hesapEmail, EmailConfirmed = true };
                    var userResult = await _userManager.CreateAsync(user, hesapSifre);
                    if (!userResult.Succeeded)
                    {
                        foreach (var err in userResult.Errors)
                            ModelState.AddModelError("", err.Description);

                        ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
                        ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
                        return View(veteriner);
                    }

                    await _userManager.AddToRoleAsync(user, "Veteriner");
                    veteriner.UserId = user.Id;
                }

                if (seciliHizmetIds.Length > 0)
                {
                    var hizmetler = await _context.Hizmetler
                        .Where(h => seciliHizmetIds.Contains(h.Id))
                        .ToListAsync();
                    veteriner.Hizmetler = hizmetler;
                }

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.SeciliHizmetIds = veteriner.Hizmetler.Select(h => h.Id).ToList();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Veteriner veteriner, int[] seciliHizmetIds)
        {
            if (id != veteriner.Id) return NotFound();

            var mevcut = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (mevcut == null) return NotFound();

            if (ModelState.IsValid)
            {
                mevcut.KlinikId = veteriner.KlinikId;
                mevcut.AdSoyad = veteriner.AdSoyad;
                mevcut.UzmanlikAlani = veteriner.UzmanlikAlani;
                mevcut.MusaitlikBaslangic = veteriner.MusaitlikBaslangic;
                mevcut.MusaitlikBitis = veteriner.MusaitlikBitis;

                mevcut.Hizmetler.Clear();
                if (seciliHizmetIds.Length > 0)
                {
                    var hizmetler = await _context.Hizmetler
                        .Where(h => seciliHizmetIds.Contains(h.Id))
                        .ToListAsync();
                    foreach (var h in hizmetler)
                    {
                        mevcut.Hizmetler.Add(h);
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Klinikler = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.SeciliHizmetIds = seciliHizmetIds.ToList();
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

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuService _randevuService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            RandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var query = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .OrderByDescending(r => r.TarihSaat)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);
            }

            var randevular = await query.ToListAsync();
            return View(randevular);
        }

        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = User.IsInRole("Admin")
                ? await _context.EvcilHayvanlar.ToListAsync()
                : await _context.EvcilHayvanlar.Where(h => h.SahipId == userId).ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");
            ViewBag.Veterinerler = new SelectList(_context.Veterinerler, "Id", "AdSoyad");
            ViewBag.Hizmetler = new SelectList(_context.Hizmetler, "Id", "Ad");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null) return NotFound();

            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var sonuc = await _randevuService.RandevuOlusturAsync(evcilHayvanId, veterinerId, hizmetId, tarihSaat);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Mesaj);

            var hayvanlar = User.IsInRole("Admin")
                ? await _context.EvcilHayvanlar.ToListAsync()
                : await _context.EvcilHayvanlar.Where(h => h.SahipId == userId).ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", evcilHayvanId);
            ViewBag.Veterinerler = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerId);
            ViewBag.Hizmetler = new SelectList(_context.Hizmetler, "Id", "Ad", hizmetId);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            await _randevuService.DurumGuncelleAsync(id, "Onaylandi");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            await _randevuService.DurumGuncelleAsync(id, "Reddedildi");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotuEkle(int id, string muayeneNotu)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            await _randevuService.DurumGuncelleAsync(id, randevu.Durum, muayeneNotu);
            return RedirectToAction(nameof(Index));
        }
    }
}

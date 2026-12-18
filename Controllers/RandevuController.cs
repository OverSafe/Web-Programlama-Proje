using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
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

        private bool RandevuGoruntulemeYetkisiVarMi(Randevu randevu, string? userId)
        {
            if (User.IsInRole("Admin"))
                return true;

            if (User.IsInRole("Veteriner") && randevu.Veteriner?.UserId == userId)
                return true;

            if (randevu.EvcilHayvan?.SahipId == userId)
                return true;

            return false;
        }

        private bool VeterinerVeyaAdminYetkiliMi(Randevu randevu, string? userId)
        {
            if (User.IsInRole("Admin"))
                return true;

            return User.IsInRole("Veteriner") && randevu.Veteriner?.UserId == userId;
        }

        private async Task DropdownlariDoldurAsync(string? userId, int? hayvanId = null, int? veterinerId = null, int? hizmetId = null)
        {
            var hayvanlar = User.IsInRole("Admin")
                ? await _context.EvcilHayvanlar.ToListAsync()
                : await _context.EvcilHayvanlar.Where(h => h.SahipId == userId).ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
            ViewBag.Veterinerler = new SelectList(await _context.Veterinerler.ToListAsync(), "Id", "AdSoyad", veterinerId);
            ViewBag.Hizmetler = new SelectList(await _context.Hizmetler.ToListAsync(), "Id", "Ad", hizmetId);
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

            if (User.IsInRole("Admin"))
            {
                // Admin tüm randevuları görür
            }
            else if (User.IsInRole("Veteriner"))
            {
                query = query.Where(r => r.Veteriner != null && r.Veteriner.UserId == userId);
            }
            else
            {
                query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);
            }

            var randevular = await query.ToListAsync();
            return View(randevular);
        }

        public async Task<IActionResult> Details(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!RandevuGoruntulemeYetkisiVarMi(randevu, userId))
                return Forbid();

            return View(randevu);
        }

        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            await DropdownlariDoldurAsync(userId);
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
                return Forbid();

            var sonuc = await _randevuService.RandevuOlusturAsync(evcilHayvanId, veterinerId, hizmetId, tarihSaat);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Mesaj);
            await DropdownlariDoldurAsync(userId, evcilHayvanId, veterinerId, hizmetId);
            return View();
        }

        public async Task<IActionResult> Edit(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && (randevu.EvcilHayvan?.SahipId != userId || randevu.Durum != "Bekliyor"))
                return Forbid();

            await DropdownlariDoldurAsync(userId, randevu.EvcilHayvanId, randevu.VeterinerId, randevu.HizmetId);
            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && (randevu.EvcilHayvan?.SahipId != userId || randevu.Durum != "Bekliyor"))
                return Forbid();

            var sonuc = await _randevuService.RandevuGuncelleAsync(id, veterinerId, hizmetId, tarihSaat);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Mesaj);
            await DropdownlariDoldurAsync(userId, randevu.EvcilHayvanId, veterinerId, hizmetId);
            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (randevu.EvcilHayvan?.SahipId != userId && !User.IsInRole("Admin"))
                return Forbid();

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!VeterinerVeyaAdminYetkiliMi(randevu, _userManager.GetUserId(User)))
                return Forbid();

            await _randevuService.DurumGuncelleAsync(id, "Onaylandi");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!VeterinerVeyaAdminYetkiliMi(randevu, _userManager.GetUserId(User)))
                return Forbid();

            await _randevuService.DurumGuncelleAsync(id, "Reddedildi");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotuEkle(int id, string muayeneNotu)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!VeterinerVeyaAdminYetkiliMi(randevu, _userManager.GetUserId(User)))
                return Forbid();

            await _randevuService.DurumGuncelleAsync(id, randevu.Durum, muayeneNotu);
            return RedirectToAction(nameof(Index));
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{
    [Authorize]
    public class AsiKaydiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AsiKaydiController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<bool> ErisimYetkisiVarMiAsync(int evcilHayvanId)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Veteriner"))
                return true;

            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            var userId = _userManager.GetUserId(User);
            return hayvan != null && hayvan.SahipId == userId;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiKaydi asiKaydi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asiKaydi.EvcilHayvanId);
            if (hayvan == null) return NotFound();

            if (!await ErisimYetkisiVarMiAsync(asiKaydi.EvcilHayvanId))
                return Forbid();

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(asiKaydi);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", "EvcilHayvan", new { id = asiKaydi.EvcilHayvanId });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return NotFound();

            if (!await ErisimYetkisiVarMiAsync(asi.EvcilHayvanId))
                return Forbid();

            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AsiKaydi asiKaydi)
        {
            if (id != asiKaydi.Id) return NotFound();

            var mevcut = await _context.AsiKayitlari.FindAsync(id);
            if (mevcut == null) return NotFound();

            if (!await ErisimYetkisiVarMiAsync(mevcut.EvcilHayvanId))
                return Forbid();

            if (ModelState.IsValid)
            {
                mevcut.AsiAdi = asiKaydi.AsiAdi;
                mevcut.YapildigiTarih = asiKaydi.YapildigiTarih;
                mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;

                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
            }

            return View(asiKaydi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return NotFound();

            if (!await ErisimYetkisiVarMiAsync(asi.EvcilHayvanId))
                return Forbid();

            int hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
        }
    }
}

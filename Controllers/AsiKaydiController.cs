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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiKaydi asiKaydi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asiKaydi.EvcilHayvanId);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(asiKaydi);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", "EvcilHayvan", new { id = asiKaydi.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return NotFound();

            var hayvan = await _context.EvcilHayvanlar.FindAsync(asi.EvcilHayvanId);
            var userId = _userManager.GetUserId(User);
            if (hayvan != null && hayvan.SahipId != userId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                return Forbid();
            }

            int hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
        }
    }
}

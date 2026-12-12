using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (User.IsInRole("Admin") || User.IsInRole("Veteriner"))
            {
                var tumHayvanlar = await _context.EvcilHayvanlar.ToListAsync();
                return View(tumHayvanlar);
            }

            var hayvanlarim = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .ToListAsync();
            return View(hayvanlarim);
        }

        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                return Forbid(); // Başka üyenin hayvanını görmesini engelle
            }

            return View(hayvan);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            ModelState.Remove("SahipId");
            if (ModelState.IsValid)
            {
                hayvan.SahipId = _userManager.GetUserId(User) ?? "";

                if (fotograf != null && fotograf.Length > 0)
                {
                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
                    Directory.CreateDirectory(uploadsDir);
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName);
                    var filePath = Path.Combine(uploadsDir, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await fotograf.CopyToAsync(stream);
                    }
                    hayvan.FotografYolu = "/uploads/" + fileName;
                }

                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id) return NotFound();

            var mevcut = await _context.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
            if (mevcut == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (mevcut.SahipId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            ModelState.Remove("SahipId");
            if (ModelState.IsValid)
            {
                hayvan.SahipId = mevcut.SahipId;
                hayvan.FotografYolu = mevcut.FotografYolu;

                if (fotograf != null && fotograf.Length > 0)
                {
                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
                    Directory.CreateDirectory(uploadsDir);
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName);
                    var filePath = Path.Combine(uploadsDir, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await fotograf.CopyToAsync(stream);
                    }
                    hayvan.FotografYolu = "/uploads/" + fileName;
                }

                _context.Update(hayvan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (hayvan.SahipId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}

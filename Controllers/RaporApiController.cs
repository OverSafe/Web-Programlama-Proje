using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{
    [Route("api/rapor")]
    [ApiController]
    public class RaporApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RaporApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/rapor/veterinerler
        [HttpGet("veterinerler")]
        public async Task<ActionResult<IEnumerable<VeterinerDto>>> GetVeterinerler()
        {
            var liste = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : "-",
                    Musaitlik = $"{v.MusaitlikBaslangic:hh\\:mm} - {v.MusaitlikBitis:hh\\:mm}"
                })
                .ToListAsync();

            return Ok(liste);
        }

        // GET: api/rapor/asilar/5
        [HttpGet("asilar/{hayvanId}")]
        public async Task<ActionResult<IEnumerable<AsiRaporDto>>> GetHayvanAsilari(int hayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

            var bugun = DateTime.Today;
            var asilar = await _context.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiRaporDto
                {
                    HayvanAdi = hayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    YaklasiyorMu = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun && a.SonrakiDozTarihi.Value <= bugun.AddDays(30)
                })
                .ToListAsync();

            return Ok(asilar);
        }

        // GET: api/rapor/ciro
        [HttpGet("ciro")]
        public async Task<ActionResult<IEnumerable<HizmetCiroDto>>> GetHizmetCiroRaporu()
        {
            var rapor = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != "Reddedildi")
                .GroupBy(r => r.Hizmet != null ? r.Hizmet.Ad : "Diğer")
                .Select(g => new HizmetCiroDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(x => x.ToplamUcret)
                })
                .ToListAsync();

            return Ok(rapor);
        }
    }
}

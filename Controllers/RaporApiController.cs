using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers
{
    [Route("api/rapor")]
    [ApiController]
    public class RaporApiController : ControllerBase
    {
        private const string ApiAuthSchemes = "Identity.Application," + McpTokenAuthenticationHandler.SchemeName;

        private readonly ApplicationDbContext _context;
        private readonly RandevuService _randevuService;
        private readonly UserManager<IdentityUser> _userManager;

        public RaporApiController(
            ApplicationDbContext context,
            RandevuService randevuService,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _randevuService = randevuService;
            _userManager = userManager;
        }

        // GET: api/rapor/veterinerler
        [HttpGet("veterinerler")]
        public async Task<ActionResult<IEnumerable<VeterinerDto>>> GetVeterinerler()
        {
            var liste = await _randevuService.TumVeterinerleriGetirAsync();
            return Ok(liste);
        }

        // GET: api/rapor/uygun-saatler?hizmetId=1&tarih=2026-12-20
        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<IEnumerable<UygunSaatDto>>> GetUygunSaatler(int hizmetId, string tarih)
        {
            if (!DateTime.TryParse(tarih, out var hedefTarih))
                return BadRequest(new { mesaj = "Geçersiz tarih formatı. Örnek: 2026-12-20" });

            var sonuc = await _randevuService.UygunHekimVeSaatleriGetirAsync(hizmetId, hedefTarih);
            if (!sonuc.Basarili)
                return NotFound(new { mesaj = sonuc.Mesaj });

            return Ok(sonuc.Liste);
        }

        // GET: api/rapor/asilar/1
        [HttpGet("asilar/{hayvanId}")]
        [Authorize(AuthenticationSchemes = ApiAuthSchemes)]
        public async Task<ActionResult<IEnumerable<AsiRaporDto>>> GetHayvanAsilari(int hayvanId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            bool tumunuGorebilir = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sonuc = await _randevuService.HayvanAsiTakvimiGetirAsync(hayvanId, null, userId, tumunuGorebilir);
            if (sonuc.DurumKodu == 404)
                return NotFound(new { mesaj = sonuc.Mesaj });
            if (sonuc.DurumKodu == 403)
                return Forbid();

            return Ok(sonuc.Liste);
        }

        // GET: api/rapor/ciro
        [HttpGet("ciro")]
        [Authorize(Roles = "Admin,Veteriner", AuthenticationSchemes = ApiAuthSchemes)]
        public async Task<ActionResult<IEnumerable<HizmetCiroDto>>> GetHizmetCiroRaporu()
        {
            var rapor = await _randevuService.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }

        // POST: api/rapor/randevu
        [HttpPost("randevu")]
        [Authorize(AuthenticationSchemes = ApiAuthSchemes)]
        public async Task<ActionResult<RandevuSonucDto>> PostRandevu([FromBody] RandevuOlusturDto dto)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(dto.EvcilHayvanId);
            if (hayvan == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
                return Forbid();

            var sonuc = await _randevuService.RandevuOlusturAsync(
                dto.EvcilHayvanId, dto.VeterinerId, dto.HizmetId, dto.TarihSaat);

            if (!sonuc.Basarili || sonuc.Randevu == null)
                return BadRequest(new { mesaj = sonuc.Mesaj });

            var cevap = new RandevuSonucDto
            {
                Id = sonuc.Randevu.Id,
                TarihSaat = sonuc.Randevu.TarihSaat,
                Durum = sonuc.Randevu.Durum,
                ToplamUcret = sonuc.Randevu.ToplamUcret,
                SureDakika = sonuc.Randevu.SureDakika,
                Mesaj = sonuc.Mesaj
            };

            return StatusCode(StatusCodes.Status201Created, cevap);
        }
    }
}

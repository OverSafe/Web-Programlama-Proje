using System.ComponentModel;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.McpTools
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private readonly ApplicationDbContext _context;
        private readonly RandevuService _randevuService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerMcpTools(
            ApplicationDbContext context,
            RandevuService randevuService,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _randevuService = randevuService;
            _httpContextAccessor = httpContextAccessor;
        }

        private string? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih için uygun olan veteriner hekimleri ve müsait saat aralıklarını listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet ID")] int hizmetId,
            [Description("Tarih (yyyy-MM-dd formatında)")] string tarih)
        {
            if (!DateTime.TryParse(tarih, out var hedefTarih))
                return "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz.";

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return "Belirtilen hizmet bulunamadı.";

            var veterinerler = await _context.Veterinerler.ToListAsync();
            var doluRandevular = await _context.Randevular
                .Where(r => r.TarihSaat.Date == hedefTarih.Date && r.Durum != "Reddedildi")
                .ToListAsync();

            var sonuc = new List<string>();
            foreach (var vet in veterinerler)
            {
                var vetRandevulari = doluRandevular.Where(r => r.VeterinerId == vet.Id).ToList();
                var doluSaatler = vetRandevulari.Select(r => $"{r.TarihSaat:HH:mm}-{r.TarihSaat.AddMinutes(r.SureDakika):HH:mm}");
                var doluMetin = doluSaatler.Any() ? string.Join(", ", doluSaatler) : "Yok";
                sonuc.Add($"{vet.AdSoyad} ({vet.UzmanlikAlani}) | Çalışma: {vet.MusaitlikBaslangic:hh\\:mm}-{vet.MusaitlikBitis:hh\\:mm} | Dolu Saatler: {doluMetin}");
            }

            return sonuc.Any() ? string.Join("\n", sonuc) : "Kayıtlı veteriner bulunamadı.";
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını listeler.")]
        public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı")] string hayvanAdi)
        {
            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Ad.ToLower() == hayvanAdi.ToLower() && (userId == null || h.SahipId == userId));

            if (hayvan == null)
                return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

            if (!hayvan.AsiKayitlari.Any())
                return $"{hayvan.Ad} için henüz kayıtlı bir aşı bulunmamaktadır.";

            var satirlar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => $"- {a.AsiAdi}: Yapıldı ({a.YapildigiTarih:dd.MM.yyyy})" +
                             (a.SonrakiDozTarihi.HasValue ? $", Sonraki Doz: {a.SonrakiDozTarihi.Value:dd.MM.yyyy}" : ""));

            return $"{hayvan.Ad} Aşı Takvimi:\n" + string.Join("\n", satirlar);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Bekliyor durumunda yeni bir randevu oluşturur; çakışma varsa nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil Hayvan ID")] int evcilHayvanId,
            [Description("Veteriner ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm)")] string tarihSaat)
        {
            if (!DateTime.TryParse(tarihSaat, out var dt))
                return "Geçersiz tarih/saat formatı. Örnek: 2026-12-20 14:00";

            var userId = GetCurrentUserId();
            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return "Evcil hayvan bulunamadı.";

            if (userId != null && hayvan.SahipId != userId)
                return "Yetkisiz işlem: Sadece kendi evcil hayvanınız için randevu alabilirsiniz.";

            var sonuc = await _randevuService.RandevuOlusturAsync(evcilHayvanId, veterinerId, hizmetId, dt);
            return sonuc.Mesaj;
        }
    }
}

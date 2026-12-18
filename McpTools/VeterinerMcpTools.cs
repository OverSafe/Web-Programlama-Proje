using System.ComponentModel;
using System.Security.Claims;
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

        private ClaimsPrincipal? CurrentUser => _httpContextAccessor.HttpContext?.User;

        private string? GetCurrentUserId()
        {
            return CurrentUser?.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private bool IsAdminOrVeteriner()
        {
            return CurrentUser != null && (CurrentUser.IsInRole("Admin") || CurrentUser.IsInRole("Veteriner"));
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih için uygun olan veteriner hekimleri ve boş saatleri listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet ID")] int hizmetId,
            [Description("Tarih (yyyy-MM-dd formatında)")] string tarih)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen giriş yapın veya geçerli bir MCP token kullanın.";

            if (!DateTime.TryParse(tarih, out var hedefTarih))
                return "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz.";

            var sonuc = await _randevuService.UygunHekimVeSaatleriGetirAsync(hizmetId, hedefTarih);
            if (!sonuc.Basarili || sonuc.Liste == null)
                return sonuc.Mesaj;

            if (!sonuc.Liste.Any())
                return "Bu hizmet için kayıtlı veteriner bulunamadı.";

            var satirlar = sonuc.Liste.Select(v =>
            {
                var saatMetni = v.BosSaatler.Any() ? string.Join(", ", v.BosSaatler) : "Boş saat yok";
                return $"{v.VeterinerAdSoyad} (ID: {v.VeterinerId}, {v.UzmanlikAlani}) | Çalışma: {v.CalismaSaatleri} | Boş Saatler: {saatMetni}";
            });

            return string.Join("\n", satirlar);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını listeler.")]
        public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı")] string hayvanAdi)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen giriş yapın veya geçerli bir MCP token kullanın.";

            var sonuc = await _randevuService.HayvanAsiTakvimiGetirAsync(
                null, hayvanAdi, userId, IsAdminOrVeteriner());

            if (sonuc.DurumKodu != 200 || sonuc.Liste == null)
                return sonuc.Mesaj;

            if (!sonuc.Liste.Any())
                return $"{hayvanAdi} için henüz kayıtlı bir aşı bulunmamaktadır.";

            var satirlar = sonuc.Liste.Select(a =>
                $"- {a.AsiAdi}: Yapıldı ({a.YapildigiTarih:dd.MM.yyyy})" +
                (a.SonrakiDozTarihi.HasValue ? $", Sonraki Doz: {a.SonrakiDozTarihi.Value:dd.MM.yyyy}" : "") +
                (a.YaklasiyorMu ? " [YAKLAŞIYOR]" : ""));

            return $"{sonuc.Liste.First().HayvanAdi} Aşı Takvimi:\n" + string.Join("\n", satirlar);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Bekliyor durumunda yeni bir randevu oluşturur; çakışma varsa nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil Hayvan ID")] int evcilHayvanId,
            [Description("Veteriner ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm)")] string tarihSaat)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen giriş yapın veya geçerli bir MCP token kullanın.";

            if (!DateTime.TryParse(tarihSaat, out var dt))
                return "Geçersiz tarih/saat formatı. Örnek: 2026-12-20 14:00";

            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return "Evcil hayvan bulunamadı.";

            if (CurrentUser?.IsInRole("Admin") != true && hayvan.SahipId != userId)
                return "Yetkisiz işlem: Sadece kendi evcil hayvanınız için randevu alabilirsiniz.";

            var sonuc = await _randevuService.RandevuOlusturAsync(evcilHayvanId, veterinerId, hizmetId, dt);
            return sonuc.Mesaj;
        }
    }
}

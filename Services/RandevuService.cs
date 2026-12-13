using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services
{
    public class RandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
            if (veteriner == null)
                return (false, "Seçilen veteriner bulunamadı.", null);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı.", null);

            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return (false, "Seçilen evcil hayvan bulunamadı.", null);

            if (tarihSaat < DateTime.Now)
                return (false, "Geçmiş bir tarihe randevu alınamaz.", null);

            // Hekim müsaitlik saatleri kontrolü
            var baslangicSaat = tarihSaat.TimeOfDay;
            var bitisSaat = baslangicSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            if (baslangicSaat < veteriner.MusaitlikBaslangic || bitisSaat > veteriner.MusaitlikBitis)
            {
                return (false, $"Hekim sadece {veteriner.MusaitlikBaslangic:hh\\:mm} - {veteriner.MusaitlikBitis:hh\\:mm} saatleri arasında müsaittir.", null);
            }

            // Aynı gün için önceki randevularla çakışma kontrolü (Reddedilenler hariç)
            var gununRandevulari = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.TarihSaat.Date == tarihSaat.Date
                         && r.Durum != "Reddedildi")
                .ToListAsync();

            var yeniBitis = tarihSaat.AddMinutes(hizmet.SureDakika);

            foreach (var mevcut in gununRandevulari)
            {
                var mevcutBitis = mevcut.TarihSaat.AddMinutes(mevcut.SureDakika);
                if (tarihSaat < mevcutBitis && yeniBitis > mevcut.TarihSaat)
                {
                    return (false, $"Seçilen saat {mevcut.TarihSaat:HH:mm} - {mevcutBitis:HH:mm} arasındaki başka bir randevu ile çakışıyor.", null);
                }
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                TarihSaat = tarihSaat,
                SureDakika = hizmet.SureDakika,
                ToplamUcret = hizmet.Ucret,
                Durum = "Bekliyor"
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return (true, "Randevu başarıyla oluşturuldu (Onay bekliyor).", randevu);
        }

        public async Task<bool> DurumGuncelleAsync(int randevuId, string yeniDurum, string? muayeneNotu = null)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return false;

            randevu.Durum = yeniDurum;
            if (!string.IsNullOrWhiteSpace(muayeneNotu))
            {
                randevu.MuayeneNotu = muayeneNotu;
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}

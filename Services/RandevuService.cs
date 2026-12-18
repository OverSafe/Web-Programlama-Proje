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

        private async Task<(bool Uygun, string Mesaj, Hizmet? Hizmet)> RandevuKurallariniKontrolEtAsync(
            int veterinerId, int hizmetId, DateTime tarihSaat, int? haricRandevuId = null)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return (false, "Seçilen veteriner bulunamadı.", null);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı.", null);

            if (veteriner.Hizmetler.Any() && !veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return (false, "Seçilen veteriner bu hizmeti vermemektedir.", null);

            if (tarihSaat < DateTime.Now)
                return (false, "Geçmiş bir tarihe randevu alınamaz.", null);

            var baslangicSaat = tarihSaat.TimeOfDay;
            var bitisSaat = baslangicSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            if (baslangicSaat < veteriner.MusaitlikBaslangic || bitisSaat > veteriner.MusaitlikBitis)
            {
                return (false, $"Hekim sadece {veteriner.MusaitlikBaslangic:hh\\:mm} - {veteriner.MusaitlikBitis:hh\\:mm} saatleri arasında müsaittir.", null);
            }

            var gununRandevulari = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.TarihSaat.Date == tarihSaat.Date
                         && r.Durum != "Reddedildi"
                         && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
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

            return (true, string.Empty, hizmet);
        }

        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return (false, "Seçilen evcil hayvan bulunamadı.", null);

            var kontrol = await RandevuKurallariniKontrolEtAsync(veterinerId, hizmetId, tarihSaat);
            if (!kontrol.Uygun || kontrol.Hizmet == null)
                return (false, kontrol.Mesaj, null);

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                TarihSaat = tarihSaat,
                SureDakika = kontrol.Hizmet.SureDakika,
                ToplamUcret = kontrol.Hizmet.Ucret,
                Durum = "Bekliyor"
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return (true, "Randevu başarıyla oluşturuldu (Onay bekliyor).", randevu);
        }

        public async Task<(bool Basarili, string Mesaj)> RandevuGuncelleAsync(
            int randevuId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return (false, "Randevu bulunamadı.");

            var kontrol = await RandevuKurallariniKontrolEtAsync(veterinerId, hizmetId, tarihSaat, randevuId);
            if (!kontrol.Uygun || kontrol.Hizmet == null)
                return (false, kontrol.Mesaj);

            randevu.VeterinerId = veterinerId;
            randevu.HizmetId = hizmetId;
            randevu.TarihSaat = tarihSaat;
            randevu.SureDakika = kontrol.Hizmet.SureDakika;
            randevu.ToplamUcret = kontrol.Hizmet.Ucret;

            await _context.SaveChangesAsync();
            return (true, "Randevu başarıyla güncellendi.");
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

        public async Task<(bool Basarili, string Mesaj, List<UygunSaatDto>? Liste)> UygunHekimVeSaatleriGetirAsync(
            int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Hizmet bulunamadı.", null);

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Where(v => !v.Hizmetler.Any() || v.Hizmetler.Any(h => h.Id == hizmetId))
                .ToListAsync();

            var gununRandevulari = await _context.Randevular
                .Where(r => r.TarihSaat.Date == tarih.Date && r.Durum != "Reddedildi")
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();
            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
            var adim = TimeSpan.FromMinutes(30);

            foreach (var vet in veterinerler)
            {
                var vetRandevulari = gununRandevulari.Where(r => r.VeterinerId == vet.Id).ToList();
                var bosSaatler = new List<string>();

                for (var saat = vet.MusaitlikBaslangic; saat + sure <= vet.MusaitlikBitis; saat += adim)
                {
                    var slotBaslangic = tarih.Date.Add(saat);
                    var slotBitis = slotBaslangic.Add(sure);

                    if (slotBaslangic < DateTime.Now)
                        continue;

                    bool cakisiyor = vetRandevulari.Any(r =>
                    {
                        var rBitis = r.TarihSaat.AddMinutes(r.SureDakika);
                        return slotBaslangic < rBitis && slotBitis > r.TarihSaat;
                    });

                    if (!cakisiyor)
                    {
                        bosSaatler.Add(saat.ToString(@"hh\:mm"));
                    }
                }

                sonuc.Add(new UygunSaatDto
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlani = vet.UzmanlikAlani,
                    CalismaSaatleri = $"{vet.MusaitlikBaslangic:hh\\:mm} - {vet.MusaitlikBitis:hh\\:mm}",
                    BosSaatler = bosSaatler
                });
            }

            return (true, string.Empty, sonuc);
        }

        public async Task<(int DurumKodu, string Mesaj, List<AsiRaporDto>? Liste)> HayvanAsiTakvimiGetirAsync(
            int? hayvanId, string? hayvanAdi, string userId, bool tumunuGorebilir)
        {
            EvcilHayvan? hayvan = null;

            if (hayvanId.HasValue)
            {
                hayvan = await _context.EvcilHayvanlar
                    .Include(h => h.AsiKayitlari)
                    .FirstOrDefaultAsync(h => h.Id == hayvanId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var adKucuk = hayvanAdi.Trim().ToLower();
                hayvan = await _context.EvcilHayvanlar
                    .Include(h => h.AsiKayitlari)
                    .Where(h => h.Ad.ToLower() == adKucuk)
                    .OrderByDescending(h => h.SahipId == userId)
                    .FirstOrDefaultAsync();
            }

            if (hayvan == null)
                return (404, "Evcil hayvan bulunamadı.", null);

            if (!tumunuGorebilir && hayvan.SahipId != userId)
                return (403, "Bu hayvana erişim yetkiniz yok.", null);

            var bugun = DateTime.Today;
            var asilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiRaporDto
                {
                    HayvanAdi = hayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    YaklasiyorMu = a.SonrakiDozTarihi.HasValue
                                   && a.SonrakiDozTarihi.Value >= bugun
                                   && a.SonrakiDozTarihi.Value <= bugun.AddDays(30)
                })
                .ToList();

            return (200, string.Empty, asilar);
        }

        public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync()
        {
            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : "-",
                    Musaitlik = $"{v.MusaitlikBaslangic:hh\\:mm} - {v.MusaitlikBitis:hh\\:mm}",
                    Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }

        public async Task<List<HizmetCiroDto>> HizmetCiroRaporuGetirAsync()
        {
            var randevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != "Reddedildi")
                .ToListAsync();

            return randevular
                .GroupBy(r => r.Hizmet != null ? r.Hizmet.Ad : "Diğer")
                .Select(g => new HizmetCiroDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(x => x.ToplamUcret)
                })
                .ToList();
        }
    }
}

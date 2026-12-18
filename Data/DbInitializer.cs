using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data
{
    public static class DbInitializer
    {
        private static async Task<IdentityUser> KullaniciOlusturVeyaGetirAsync(
            UserManager<IdentityUser> userManager, string email, string sifre, string rol)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, sifre);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, rol);
                }
            }
            else if (!await userManager.IsInRoleAsync(user, rol))
            {
                await userManager.AddToRoleAsync(user, rol);
            }

            return user;
        }

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // Varsayılan kullanıcılar
            await KullaniciOlusturVeyaGetirAsync(userManager, "b241210008@sakarya.edu.tr", "sau", "Admin");
            var vetUser1 = await KullaniciOlusturVeyaGetirAsync(userManager, "veteriner@sakarya.edu.tr", "sau", "Veteriner");
            var vetUser2 = await KullaniciOlusturVeyaGetirAsync(userManager, "veteriner2@sakarya.edu.tr", "sau", "Veteriner");
            var uyeUser = await KullaniciOlusturVeyaGetirAsync(userManager, "uye@sakarya.edu.tr", "sau", "Uye");

            // Üye için varsayılan MCP API token yoksa üret
            var mevcutToken = await userManager.GetAuthenticationTokenAsync(uyeUser, "Mcp", "ApiToken");
            if (string.IsNullOrEmpty(mevcutToken))
            {
                await userManager.SetAuthenticationTokenAsync(uyeUser, "Mcp", "ApiToken", Guid.NewGuid().ToString("N"));
            }

            // Klinik ve Hizmetler
            if (!await context.Klinikler.AnyAsync())
            {
                var klinik = new Klinik
                {
                    Ad = "Pati Dostu Veteriner Kliniği",
                    Adres = "Serdivan / Sakarya",
                    Telefon = "0264 555 0101",
                    CalismaSaatleri = "09:00 - 18:00"
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();

                var muayene = new Hizmet
                {
                    Ad = "Genel Muayene",
                    Aciklama = "Genel sağlık kontrolü ve fiziksel muayene",
                    SureDakika = 30,
                    Ucret = 500,
                    KlinikId = klinik.Id
                };
                var asi = new Hizmet
                {
                    Ad = "Karma Aşı",
                    Aciklama = "Kedi/köpek rutin koruyucu aşı uygulaması",
                    SureDakika = 20,
                    Ucret = 450,
                    KlinikId = klinik.Id
                };
                var dis = new Hizmet
                {
                    Ad = "Diş Temizliği",
                    Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı",
                    SureDakika = 45,
                    Ucret = 1200,
                    KlinikId = klinik.Id
                };
                var kisirlastirma = new Hizmet
                {
                    Ad = "Kısırlaştırma",
                    Aciklama = "Cerrahi operasyon ve operasyon sonrası bakım",
                    SureDakika = 90,
                    Ucret = 3500,
                    KlinikId = klinik.Id
                };

                context.Hizmetler.AddRange(muayene, asi, dis, kisirlastirma);
                await context.SaveChangesAsync();

                var vet1 = new Veteriner
                {
                    AdSoyad = "Dr. Ahmet Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan ve Cerrahi",
                    MusaitlikBaslangic = new TimeSpan(9, 0, 0),
                    MusaitlikBitis = new TimeSpan(17, 0, 0),
                    KlinikId = klinik.Id,
                    UserId = vetUser1.Id,
                    Hizmetler = new List<Hizmet> { muayene, asi, dis, kisirlastirma }
                };

                var vet2 = new Veteriner
                {
                    AdSoyad = "Dr. Zeynep Kaya",
                    UzmanlikAlani = "Dermatoloji ve İç Hastalıkları",
                    MusaitlikBaslangic = new TimeSpan(10, 0, 0),
                    MusaitlikBitis = new TimeSpan(18, 0, 0),
                    KlinikId = klinik.Id,
                    UserId = vetUser2.Id,
                    Hizmetler = new List<Hizmet> { muayene, asi, dis }
                };

                context.Veterinerler.AddRange(vet1, vet2);
                await context.SaveChangesAsync();

                var pamuk = new EvcilHayvan
                {
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Van Kedisi",
                    DogumTarihi = DateTime.Today.AddYears(-2),
                    Kilo = 4.2,
                    SahipId = uyeUser.Id
                };
                context.EvcilHayvanlar.Add(pamuk);
                await context.SaveChangesAsync();

                context.AsiKayitlari.AddRange(
                    new AsiKaydi
                    {
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-6),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                        EvcilHayvanId = pamuk.Id
                    },
                    new AsiKaydi
                    {
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-11).AddDays(-15),
                        SonrakiDozTarihi = DateTime.Today.AddDays(15),
                        EvcilHayvanId = pamuk.Id
                    }
                );

                // Gelecek ilk iş günü saat 10:00 için örnek randevu
                var randevuGunu = DateTime.Today.AddDays(1);
                while (randevuGunu.DayOfWeek == DayOfWeek.Saturday || randevuGunu.DayOfWeek == DayOfWeek.Sunday)
                {
                    randevuGunu = randevuGunu.AddDays(1);
                }

                context.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vet1.Id,
                    HizmetId = muayene.Id,
                    TarihSaat = randevuGunu.AddHours(10),
                    SureDakika = muayene.SureDakika,
                    ToplamUcret = muayene.Ucret,
                    Durum = "Bekliyor"
                });

                await context.SaveChangesAsync();
            }
        }
    }
}

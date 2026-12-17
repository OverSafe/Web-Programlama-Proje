# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası / Adı Soyadı:** [ÖĞRENCİ NUMARANIZ] - [ADINIZ SOYADINIZ]
* **Ders Grubu:** [DERS GRUBUNUZ]
* **GitHub Bağlantısı:** https://github.com/OverSafe/Web-Programlama-Proje

## Proje Hakkında
Bu proje, Web Programlama dersi 2026-2027 Güz Dönemi proje ödevi kapsamında ASP.NET Core MVC kullanılarak geliştirilmiştir. Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik saatlerini, evcil hayvanların aşı ve muayene geçmişini ve randevu süreçlerini yönetmektedir. Ayrıca yapay zekâ asistanlarının doğrudan veri sorgulayıp randevu oluşturabilmesi için bir **MCP (Model Context Protocol)** sunucusu içermektedir.

## Kullanılan Teknolojiler
- ASP.NET Core MVC (.NET)
- Entity Framework Core (Code First) & SQLite
- ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- Bootstrap 5 & jQuery Validation
- `ModelContextProtocol.AspNetCore` (MCP Sunucusu)

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    EvcilHayvan ||--o{ AsiKaydi : sahiptir
    EvcilHayvan ||--o{ Randevu : alir
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : icerir

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string CalismaSaatleri
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        time MusaitlikBaslangic
        time MusaitlikBitis
        int KlinikId FK
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string SahipId
    }
    AsiKaydi {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    Randevu {
        int Id PK
        datetime TarihSaat
        string Durum
        string MuayeneNotu
        decimal ToplamUcret
        int SureDakika
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
```

## REST API Uçları

| Metot | Uç Nokta | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/rapor/veterinerler` | Tüm veteriner hekimleri DTO olarak listeler. |
| `GET` | `/api/rapor/asilar/{hayvanId}` | Belirtilen evcil hayvanın aşı geçmişini ve yaklaşan aşılarını döner. |
| `GET` | `/api/rapor/ciro` | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner. |

**Örnek İstek:**
`GET /api/rapor/ciro`

**Örnek Cevap (200 OK):**
```json
[
  {
    "hizmetAdi": "Genel Muayene",
    "randevuSayisi": 4,
    "toplamCiro": 2000.00
  }
]
```

## MCP (Model Context Protocol) Araçları
Uygulama `/mcp` adresi üzerinden yetkilendirme korumalı MCP sunucusu sunar ve MVC/API ile aynı `RandevuService` katmanını kullanır:

1. `uygun_saatler(hizmetId, tarih)` — Belirli bir tarihte hekimlerin müsaitlik ve dolu saatlerini listeler.
2. `asi_takvimi(hayvanAdi)` — Giriş yapan kullanıcının evcil hayvanına ait aşı geçmişini ve yaklaşan dozları döner.
3. `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, tarihSaat)` — Çakışma kontrolü yaparak `Bekliyor` durumunda yeni randevu oluşturur.

## Ekran Görüntüleri
*(Uygulamayı çalıştırdıktan sonra aldığınız ekran görüntülerini ve MCP Inspector test görselini buraya ekleyebilirsiniz.)*

- Ana Sayfa / Randevu Alma Ekranı
- Admin Paneli (Klinik / Hizmet / Veteriner Yönetimi)
- MCP Inspector Araç Çağrısı Ekran Görüntüsü

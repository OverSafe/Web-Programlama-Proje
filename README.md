# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası / Adı Soyadı:** B241210008 - AYBERK GÜNAL
* **Ders Grubu:** 1-A
* **GitHub Bağlantısı:** https://github.com/OverSafe/Web-Programlama-Proje

## Proje Hakkında
Bu proje, Web Programlama dersi 2026-2027 Güz Dönemi proje ödevi kapsamında ASP.NET Core MVC kullanılarak geliştirilmiştir. Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ve verebildikleri hizmetleri, müsaitlik saatlerini, evcil hayvanların aşı ve muayene geçmişini ve randevu süreçlerini yönetmektedir. Ayrıca yapay zekâ asistanlarının doğrudan veri sorgulayıp randevu oluşturabilmesi için yetkilendirme korumalı bir **MCP (Model Context Protocol)** sunucusu içermektedir.

## Kullanılan Teknolojiler
- ASP.NET Core MVC (.NET 10 LTS)
- Entity Framework Core (Code First, Migration, LINQ) & SQLite
- ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- Bootstrap 5 & jQuery Validation
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)

## Varsayılan Kullanıcı Hesapları (Seed)
Uygulama ilk kez çalıştırıldığında otomatik migration uygulanır ve aşağıdaki örnek hesaplar/veriler oluşturulur:

| Rol | E-posta | Şifre | Açıklama |
| :--- | :--- | :--- | :--- |
| `Admin` | `b241210008@sakarya.edu.tr` | `sau` | Tüm klinik, hizmet, veteriner, randevu ve rapor yönetimi |
| `Veteriner` | `veteriner@sakarya.edu.tr` | `sau` | Dr. Ahmet Yılmaz — kendi randevularını onaylama/reddetme ve muayene notu girme |
| `Veteriner` | `veteriner2@sakarya.edu.tr` | `sau` | Dr. Zeynep Kaya — kendi randevularını yönetme |
| `Uye` | `uye@sakarya.edu.tr` | `sau` | Hayvan sahibi (örnek evcil hayvan: Pamuk) |

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    Veteriner }o--o{ Hizmet : verebilir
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
        string Aciklama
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
        string UserId
        int KlinikId FK
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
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
Tüm iş kuralları MVC, REST API ve MCP katmanlarında ortak olarak `Services/RandevuService.cs` içerisinde tanımlanmıştır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/rapor/veterinerler` | Herkese açık | Tüm veteriner hekimleri ve verebildikleri hizmetleri DTO olarak listeler (`200 OK`). |
| `GET` | `/api/rapor/uygun-saatler?hizmetId=1&tarih=2026-12-21` | Herkese açık | Seçilen hizmet ve tarih için uygun hekimleri ve boş saatleri döner (`200 OK` / `400` / `404`). |
| `GET` | `/api/rapor/asilar/{hayvanId}` | Giriş / Bearer Token | Belirtilen evcil hayvanın aşı geçmişini ve yaklaşan aşılarını döner (`200 OK` / `401` / `403` / `404`). |
| `GET` | `/api/rapor/ciro` | `Admin`, `Veteriner` | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner (`200 OK` / `401` / `403`). |
| `POST` | `/api/rapor/randevu` | Giriş / Bearer Token | Çakışma kontrolü yaparak `Bekliyor` durumunda randevu oluşturur (`201 Created` / `400` / `403` / `404`). |

**Örnek İstek 1 (Hizmete Göre Uygun Saatler):**
`GET /api/rapor/uygun-saatler?hizmetId=1&tarih=2026-12-21`

**Örnek Cevap (200 OK):**
```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan ve Cerrahi",
    "calismaSaatleri": "09:00 - 17:00",
    "bosSaatler": ["09:00", "09:30", "10:30", "11:00"]
  }
]
```

**Örnek İstek 2 (Hizmet Bazlı Ciro Raporu):**
`GET /api/rapor/ciro`

**Örnek Cevap (200 OK):**
```json
[
  {
    "hizmetAdi": "Genel Muayene",
    "randevuSayisi": 1,
    "toplamCiro": 500
  }
]
```

## MCP (Model Context Protocol) Sunucusu
Uygulama `/mcp` adresi üzerinden yetkilendirme korumalı MCP sunucusu sunar.

### Yetkilendirme
1. Uygulamaya giriş yaptıktan sonra üst menüdeki **MCP Token** (`/Account/McpToken`) sayfasından kişisel Bearer token'ınızı alın.
2. MCP Inspector veya uyumlu bir MCP istemcisinde Streamable HTTP bağlantısı için:
   - **URL:** `http://localhost:5161/mcp` (veya HTTPS portu)
   - **Header:** `Authorization: Bearer <TOKEN>`

### Sunulan Araçlar
1. `uygun_saatler(hizmetId, tarih)` — Belirli bir tarihte seçilen hizmet için uygun hekimleri ve boş saatleri listeler.
2. `asi_takvimi(hayvanAdi)` — Yalnızca oturum açmış kullanıcının kendi evcil hayvanına ait aşı geçmişini ve yaklaşan dozları döner.
3. `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, tarihSaat)` — Sahiplik ve çakışma kontrolü yaparak `Bekliyor` durumunda yeni randevu oluşturur.

## Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](screenshots/01_anasayfa.png)

### Admin Paneli - Veteriner Hekim Yönetimi
![Veteriner Hekimler](screenshots/02_admin_veterinerler.png)

### Randevu Oluşturma ve REST API Uygun Saat Sorgulama
![Randevu Al](screenshots/03_randevu_olustur.png)

### MCP Inspector Test Ekran Görüntüsü
*(Teslim öncesi MCP Inspector arayüzünden `/mcp` bağlantısı ve `asi_takvimi` / `randevu_olustur` araç çağrısının ekran görüntüsünü alıp bu bölüme ekleyiniz.)*

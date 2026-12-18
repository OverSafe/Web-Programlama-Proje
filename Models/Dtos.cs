namespace VeterinerKlinigi.Web.Models
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public string Musaitlik { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }

    public class AsiRaporDto
    {
        public string HayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public bool YaklasiyorMu { get; set; }
    }

    public class HizmetCiroDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public List<string> BosSaatler { get; set; } = new();
    }

    public class RandevuOlusturDto
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime TarihSaat { get; set; }
    }

    public class RandevuSonucDto
    {
        public int Id { get; set; }
        public DateTime TarihSaat { get; set; }
        public string Durum { get; set; } = string.Empty;
        public decimal ToplamUcret { get; set; }
        public int SureDakika { get; set; }
        public string Mesaj { get; set; } = string.Empty;
    }
}

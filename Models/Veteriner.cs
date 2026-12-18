using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(150)]
        public string UzmanlikAlani { get; set; } = string.Empty; // Örn: Küçük Hayvan, Cerrahi

        public TimeSpan MusaitlikBaslangic { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan MusaitlikBitis { get; set; } = new TimeSpan(17, 0, 0);

        public string? UserId { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}

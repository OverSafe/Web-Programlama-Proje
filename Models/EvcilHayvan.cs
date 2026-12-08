using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty; // Kedi, Köpek vb.

        [StringLength(50)]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.1, 200, ErrorMessage = "Geçerli bir kilo giriniz.")]
        public double Kilo { get; set; }

        public string? FotografYolu { get; set; }

        // Hayvan sahibinin Identity User Id'si
        public string SahipId { get; set; } = string.Empty;

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}

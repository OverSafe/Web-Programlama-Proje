using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Web.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public DateTime TarihSaat { get; set; }

        [StringLength(30)]
        public string Durum { get; set; } = "Bekliyor"; // Bekliyor, Onaylandi, Reddedildi

        [StringLength(500)]
        public string? MuayeneNotu { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ToplamUcret { get; set; }

        public int SureDakika { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}

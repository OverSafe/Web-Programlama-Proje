using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Web.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Aciklama { get; set; }

        [Range(5, 300, ErrorMessage = "Süre 5 ile 300 dakika arasında olmalıdır.")]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        public decimal Ucret { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}

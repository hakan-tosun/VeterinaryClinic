using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinaryClinic.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Süre bilgisi zorunludur.")]
        [Range(1, 1440, ErrorMessage = "Geçerli bir süre giriniz.")]
        public int DurationInMinutes { get; set; }

        public const string PricePattern = @"^[0-9]+(,[0-9]{1,2})?$";
        public const string PriceError = "Ücreti virgülle ve en fazla iki ondalık basamakla giriniz.";

        [RegularExpression(PricePattern, ErrorMessage = PriceError)]
        [Required(ErrorMessage = "Ücret bilgisi zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
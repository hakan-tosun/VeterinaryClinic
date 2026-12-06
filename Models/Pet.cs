using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinaryClinic.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hayvan türü zorunludur.")]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(50)]
        public string Breed { get; set; } = string.Empty;

        public DateOnly BirthDate { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Geçerli bir kilo giriniz.")]
        [Column(TypeName = "decimal(6,2)")]
        public decimal Weight { get; set; }

        public string OwnerId { get; set; } = string.Empty;

        public ApplicationUser Owner { get; set; } = null!;

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}

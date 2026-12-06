using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Models
{
    public class Vaccination
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        public DateOnly VaccinationDate { get; set; }

        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;
    }
}

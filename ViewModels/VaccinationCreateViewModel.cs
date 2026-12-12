using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.ViewModels
{
    public class VaccinationCreateViewModel
    {
        public int PetId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100,
            ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
        [DataType(DataType.Date)]
        public DateOnly? VaccinationDate { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500,
            ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
        public string? Notes { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.ViewModels
{
    public class ExaminationViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(2000,
            ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        public string ExaminationNotes { get; set; } = string.Empty;
    }
}
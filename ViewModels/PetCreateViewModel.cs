using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.ViewModels
{
    public class PetCreateViewModel
    {
        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(50)]
        public string Breed { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        public DateOnly? BirthDate { get; set; }

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.01, 1000,
            ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
        [RegularExpression(@"^-?[0-9]+(,[0-9]{1,2})?$",
            ErrorMessage = "Kilo en fazla iki ondalık basamak içerebilir.")]
        public decimal? Weight { get; set; }
    }
}
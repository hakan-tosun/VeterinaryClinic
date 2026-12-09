using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.ViewModels
{
    public class VeterinarianCreateViewModel
    {
        [Required(ErrorMessage = "Kullanıcı seçimi zorunludur.")]
        public string UserId { get; set; } = string.Empty;

        [RegularExpression(@"^0[0-9]{10}$",
            ErrorMessage = "Telefon numarası 0 ile başlamalı ve 11 haneli olmalıdır.")]
        public string? PhoneNumber { get; set; }

        [StringLength(1000)]
        public string? Biography { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
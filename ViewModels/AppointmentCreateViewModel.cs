using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinaryClinic.ViewModels
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
        public int? PetId { get; set; }

        [Required(ErrorMessage = "Hizmet seçiniz.")]
        public int? ServiceId { get; set; }

        [Required(ErrorMessage = "Veteriner seçiniz.")]
        public int? VeterinarianId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi seçiniz.")]
        [DataType(DataType.Date)]
        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "Randevu saati seçiniz.")]
        [DataType(DataType.Time)]
        public TimeOnly? Time { get; set; }

        [BindNever]
        public List<SelectListItem> Pets { get; set; } = new();

        [BindNever]
        public List<SelectListItem> Services { get; set; } = new();

        [BindNever]
        public List<SelectListItem> Veterinarians { get; set; } = new();
    }
}
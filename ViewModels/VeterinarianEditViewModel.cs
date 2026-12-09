using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinaryClinic.Models;

namespace VeterinaryClinic.ViewModels
{
    public class VeterinarianEditViewModel
    {
        public int Id { get; set; }

        [RegularExpression(@"^0[0-9]{10}$",
            ErrorMessage = "Telefon numarası 0 ile başlamalı ve 11 haneli olmalıdır.")]
        public string? PhoneNumber { get; set; }

        [StringLength(1000)]
        public string? Biography { get; set; }

        public bool IsActive { get; set; }

        [BindNever]
        public List<Specialty> AllSpecialties { get; set; } = new();

        public List<int> SelectedSpecialtyIds { get; set; } = new();

        [BindNever]
        public List<Service> AllServices { get; set; } = new();

        public List<int> SelectedServiceIds { get; set; } = new();

        [BindNever]
        public List<VeterinarianAvailabilityViewModel> Availabilities
        { get; set; } = new();
    }
}
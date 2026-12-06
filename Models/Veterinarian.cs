using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Models
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(1000)]
        public string? Biography { get; set; }

        public bool IsActive { get; set; } = true;

        public int ClinicId { get; set; }

        public Clinic Clinic { get; set; } = null!;

        public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

        public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;
    }
}

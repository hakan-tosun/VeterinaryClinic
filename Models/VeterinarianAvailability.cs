using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Models
{
    public class VeterinarianAvailability
    {
        public int Id { get; set; }

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public int VeterinarianId { get; set; }

        public Veterinarian Veterinarian { get; set; } = null!;
    }
}

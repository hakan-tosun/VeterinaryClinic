using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Models
{
    public class ClinicWorkingHour
    {
        public int Id { get; set; }

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly OpeningTime { get; set; }

        public TimeOnly ClosingTime { get; set; }

        public bool IsClosed { get; set; }

        public int ClinicId { get; set; }

        public Clinic Clinic { get; set; } = null!;
    }
}

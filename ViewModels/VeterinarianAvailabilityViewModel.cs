using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinaryClinic.ViewModels
{
    public class VeterinarianAvailabilityViewModel
    {
        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public bool IsAvailable { get; set; }

        [BindNever]
        public TimeOnly ClinicOpeningTime { get; set; }

        [BindNever]
        public TimeOnly ClinicClosingTime { get; set; }

        [BindNever]
        public bool IsClinicClosed { get; set; }
    }
}
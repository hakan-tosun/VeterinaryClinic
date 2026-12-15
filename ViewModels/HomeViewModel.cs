using VeterinaryClinic.Models;

namespace VeterinaryClinic.ViewModels
{
    public class HomeViewModel
    {
        public Clinic? Clinic { get; set; }

        public List<Service> Services { get; set; } = new();

        public List<ClinicWorkingHour> WorkingHours { get; set; } = new();
    }
}
namespace VeterinaryClinic.DTOs
{
    public class ServiceReportDto
    {
        public int ServiceId { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        public int TotalAppointments { get; set; }

        public int CompletedAppointments { get; set; }

        public decimal Revenue { get; set; }
    }
}
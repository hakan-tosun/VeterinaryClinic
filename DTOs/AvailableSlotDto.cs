namespace VeterinaryClinic.DTOs
{
    public class AvailableSlotDto
    {
        public int VeterinarianId { get; set; }

        public string VeterinarianName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }
    }
}
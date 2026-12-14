namespace VeterinaryClinic.DTOs
{
    public class PendingAppointmentDto
    {
        public string PetName { get; set; } = string.Empty;

        public int ServiceId { get; set; }

        public int VeterinarianId { get; set; }

        public string Date { get; set; } = string.Empty;

        public string Time { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
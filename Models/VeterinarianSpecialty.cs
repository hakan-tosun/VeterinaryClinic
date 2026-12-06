namespace VeterinaryClinic.Models
{
    public class VeterinarianSpecialty
    {
        public int VeterinarianId { get; set; }

        public Veterinarian Veterinarian { get; set; } = null!;

        public int SpecialtyId { get; set; }

        public Specialty Specialty { get; set; } = null!;
    }
}

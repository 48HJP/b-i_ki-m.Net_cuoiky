namespace HairSalonVN.API.Services.DTOs.Appointment
{
    public class AvailableSlotDto
    {
        public DateTime Time { get; set; }
        public string Label { get; set; } = string.Empty; // "08:00"
        public bool IsAvail { get; set; } = true;
    }

}

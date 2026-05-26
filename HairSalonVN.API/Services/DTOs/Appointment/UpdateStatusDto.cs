using HairSalonVN.Database.Constants;
using System.ComponentModel.DataAnnotations;

namespace HairSalonVN.API.Services.DTOs.Appointment
{
    public class UpdateStatusDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;

        public bool IsValid()
            => AppointmentStatus.All.Contains(Status);
    }
}

using System.ComponentModel.DataAnnotations;

namespace HairSalonVN.API.Services.DTOs.Appointment
{
    public class AppointmentCreateDto
    {
        [Required] public Guid ServiceId { get; set; }
        [Required] public Guid StaffId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [StringLength(500)] public string? Notes { get; set; }

        // Thông tin khách hàng (cho người chưa đăng nhập)
        public bool IsGuest { get; set; }
        public string? GuestName { get; set; }
        public string? GuestPhone { get; set; }
        public string? GuestEmail { get; set; }
    }
}

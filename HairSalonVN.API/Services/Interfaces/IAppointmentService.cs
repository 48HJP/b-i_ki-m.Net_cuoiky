using HairSalonVN.API.Services.DTOs.Appointment;
using HairSalonVN.API.Services.DTOs.Common;

namespace HairSalonVN.API.Services.Interfaces
{
    public interface IAppointmentService
    {
        // Lấy tất cả lịch hẹn (lọc theo role)
        Task<IEnumerable<AppointmentResponseDto>> GetAllAsync(
            Guid requesterId, string role);
        
        // Lấy lịch hẹn của user hiện tại (Customer hoặc Staff)
        Task<IEnumerable<AppointmentResponseDto>> GetMyAppointmentsAsync(
            Guid requesterId, string role);
        
        // Lấy lịch hẹn của một staff cụ thể (Admin)
        Task<IEnumerable<AppointmentResponseDto>> GetByStaffIdAsync(Guid staffId);

        // Lấy lịch hẹn được gán cho Staff đang đăng nhập (Dashboard Staff)
        Task<IEnumerable<AppointmentResponseDto>> GetMyShiftAppointmentsAsync(Guid userId);
        
        // Lấy lịch hẹn hôm nay của staff
        Task<IEnumerable<AppointmentResponseDto>> GetTodayAppointmentsAsync(Guid staffId);
        
        // Lấy chi tiết một lịch hẹn
        Task<AppointmentResponseDto?> GetByIdAsync(
            Guid id, Guid requesterId, string role);
        
        // Tạo lịch hẹn (Customer đã đăng nhập)
        Task<ApiResponse<AppointmentResponseDto>> CreateAsync(
            AppointmentCreateDto dto, Guid customerId);
        
        // Tạo lịch hẹn (Guest - không cần đăng nhập)
        Task<ApiResponse<AppointmentResponseDto>> GuestCreateAsync(
            AppointmentCreateDto dto);
        
        // Cập nhật trạng thái lịch hẹn
        Task<ApiResponse<object>> UpdateStatusAsync(
            Guid id, string newStatus, Guid requesterId, string role);
        
        // Lấy khung giờ trống
        Task<IEnumerable<AvailableSlotDto>> GetAvailableSlotsAsync(
            Guid staffId, Guid serviceId, DateTime date);
    }

    public interface IServiceService
    {
        Task<IEnumerable<HairSalonVN.Database.Entities.Service>> GetAllActiveAsync();
        Task<HairSalonVN.Database.Entities.Service?> GetByIdAsync(Guid id);
        Task<IEnumerable<object>> GetByServiceStaffAsync(Guid serviceId);
        Task<HairSalonVN.Database.Entities.Service> CreateAsync(
            HairSalonVN.API.Services.DTOs.Services.ServiceCreateDto dto);
        Task<ApiResponse<HairSalonVN.Database.Entities.Service>> UpdateAsync(
            Guid id, HairSalonVN.API.Services.DTOs.Services.ServiceUpdateDto dto);
        Task SoftDeleteAsync(Guid id);
    }

    public interface IStaffService
    {
        Task<IEnumerable<HairSalonVN.Database.Entities.Staff>> GetAllAsync();
        Task<IEnumerable<HairSalonVN.Database.Entities.Staff>> GetByServiceIdAsync(Guid serviceId);
        Task<HairSalonVN.Database.Entities.Staff?> GetByIdAsync(Guid id);
        Task<HairSalonVN.Database.Entities.Staff?> GetByUserIdAsync(Guid userId);
        Task<ApiResponse<object>> UpdateWorkingHoursAsync(
            Guid staffId, List<HairSalonVN.API.Services.DTOs.Staff.WorkingHourUpdateDto> dto);
    }

}

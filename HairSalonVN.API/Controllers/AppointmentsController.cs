using HairSalonVN.API.Extensions;
using HairSalonVN.API.Services.DTOs.Appointment;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _svc;
        public AppointmentsController(IAppointmentService svc) => _svc = svc;

        // GET: /api/appointments
        // Admin: lấy tất cả lịch hẹn
        // Staff: lấy lịch hẹn của staff đó
        // Customer: lấy lịch hẹn của customer đó
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAll()
        {
            var userId = User.GetId();
            var role = User.GetRole();

            var result = await _svc.GetAllAsync(userId, role);
            return Ok(ApiResponse<IEnumerable<AppointmentResponseDto>>.Ok(result));
        }

        // GET: /api/appointments/my
        // Lấy lịch hẹn của user hiện tại (Customer hoặc Staff)
        [HttpGet("my")]
        [Authorize]
        public async Task<IActionResult> GetMy()
        {
            var userId = User.GetId();
            var role = User.GetRole();

            var result = await _svc.GetMyAppointmentsAsync(userId, role);
            return Ok(ApiResponse<IEnumerable<AppointmentResponseDto>>.Ok(result));
        }

        // GET: /api/appointments/staff/{staffId}
        // Lấy lịch hẹn của một staff cụ thể (Admin only)
        [HttpGet("staff/{staffId:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetByStaff(Guid staffId)
        {
            var result = await _svc.GetByStaffIdAsync(staffId);
            return Ok(ApiResponse<IEnumerable<AppointmentResponseDto>>.Ok(result));
        }

        // GET: /api/appointments/by-staff
        // Lấy lịch hẹn được gán cho Staff đang đăng nhập
        [HttpGet("by-staff")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> GetMyShift()
        {
            var userId = User.GetId();
            var result = await _svc.GetMyShiftAppointmentsAsync(userId);
            return Ok(ApiResponse<IEnumerable<AppointmentResponseDto>>.Ok(result));
        }

        // GET: /api/appointments/today
        // Lấy lịch hẹn hôm nay của staff hiện tại
        [HttpGet("today")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> GetToday()
        {
            var userId = User.GetId();
            var result = await _svc.GetTodayAppointmentsAsync(userId);
            return Ok(ApiResponse<IEnumerable<AppointmentResponseDto>>.Ok(result));
        }

        [HttpGet("{id:guid}")]
        [Authorize]
        public async Task<IActionResult> GetById(Guid id)
        {
            var userId = User.GetId();
            var role = User.GetRole();
            var result = await _svc.GetByIdAsync(id, userId, role);
            return result is null
                ? NotFound(ApiResponse<object>.Fail("Không tìm thấy lịch hẹn"))
                : Ok(ApiResponse<AppointmentResponseDto>.Ok(result));
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(
            [FromBody] AppointmentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = User.GetId();
            var result = await _svc.CreateAsync(dto, userId);
            return result.Success
                ? CreatedAtAction(nameof(GetById),
                    new { id = result.Data!.Id }, result)
                : BadRequest(result);
        }

        [HttpPut("{id:guid}/status")]
        [Authorize]
        public async Task<IActionResult> UpdateStatus(
            Guid id, [FromBody] UpdateStatusDto dto)
        {
            if (!dto.IsValid())
                return BadRequest(ApiResponse<object>.Fail(
                    "Trạng thái không hợp lệ"));
            var userId = User.GetId();
            var role = User.GetRole();
            var result = await _svc.UpdateStatusAsync(id, dto.Status, userId, role);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // GET: /api/appointments/available-slots
        [AllowAnonymous]
        [HttpGet("available-slots")]
        public async Task<IActionResult> GetSlots(
            [FromQuery] Guid staffId,
            [FromQuery] Guid serviceId,
            [FromQuery] DateTime date)
        {
            try
            {
                var slots = await _svc.GetAvailableSlotsAsync(staffId, serviceId, date);
                return Ok(ApiResponse<IEnumerable<AvailableSlotDto>>.Ok(slots));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.Fail("Lỗi khi lấy khung giờ: " + ex.Message));
            }
        }

        // POST: /api/appointments/guest — Guest booking (không cần đăng nhập)
        [AllowAnonymous]
        [HttpPost("guest")]
        public async Task<IActionResult> GuestCreate(
            [FromBody] AppointmentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (!dto.IsGuest)
            {
                return BadRequest(ApiResponse<object>.Fail(
                    "Invalid request: guest flag required"));
            }
            var result = await _svc.GuestCreateAsync(dto);
            return result.Success
                ? CreatedAtAction(nameof(GetById),
                    new { id = result.Data!.Id }, result)
                : BadRequest(result);
        }
    }
}

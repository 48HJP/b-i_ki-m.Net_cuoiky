using HairSalonVN.API.Extensions;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.DTOs.Staff;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.Database.Constants;
using HairSalonVN.Database.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StaffController : ControllerBase
    {
        private readonly IStaffService _svc;
        public StaffController(IStaffService svc) => _svc = svc;

        private static object MapStaff(Staff s) => new
        {
            StaffId = s.Id,
            StaffName = s.User?.FullName ?? "",
            s.Id,
            s.Specialty,
            s.Bio,
            s.AvatarUrl,
            s.IsAvailable,
            UserName = s.User?.FullName ?? "",
            UserEmail = s.User?.Email ?? "",
            UserPhone = s.User?.Phone ?? "",
            Services = s.StaffServices
                .Where(ss => ss.Service != null)
                .Select(ss => ss.Service!.Name)
                .Distinct()
                .ToList(),
            WorkingHours = s.WorkingHours.Select(w => new
            {
                w.DayOfWeek,
                StartTime = w.StartTime.ToString(@"hh\:mm"),
                EndTime = w.EndTime.ToString(@"hh\:mm")
            })
        };

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] Guid? serviceId = null)
        {
            var list = serviceId.HasValue
                ? await _svc.GetByServiceIdAsync(serviceId.Value)
                : await _svc.GetAllAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(list.Select(MapStaff)));
        }

        [HttpGet("me")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> GetMe()
        {
            var staff = await _svc.GetByUserIdAsync(User.GetId());
            if (staff is null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy hồ sơ stylist"));

            return Ok(ApiResponse<object>.Ok(MapStaff(staff)));
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(Guid id)
        {
            var r = await _svc.GetByIdAsync(id);
            if (r is null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy nhân viên"));

            return Ok(ApiResponse<object>.Ok(MapStaff(r)));
        }

        [HttpPut("{id:guid}/working-hours")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> UpdateWorkingHours(
            Guid id, [FromBody] List<WorkingHourUpdateDto> dto)
        {
            var r = await _svc.UpdateWorkingHoursAsync(id, dto);
            return r.Success ? Ok(r) : BadRequest(r);
        }
    }
}

namespace HairSalonVN.API.Services.DTOs.Staff
{
    public class WorkingHourUpdateDto
    {
        public int DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
    }
}

using HairSalonVN.API.Extensions;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.Database;
using HairSalonVN.Database.Constants;
using HairSalonVN.Database.Entities;
using HairSalonVN.API.Services.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly IRepository<Review> _reviewRepo;
        private readonly IRepository<Appointment> _apptRepo;
        private readonly SalonDbContext _ctx;

        public ReviewsController(
            IRepository<Review> reviewRepo,
            IRepository<Appointment> apptRepo,
            SalonDbContext ctx)
        {
            _reviewRepo = reviewRepo;
            _apptRepo = apptRepo;
            _ctx = ctx;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var result = await _ctx.Reviews
                .AsNoTracking()
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.Id,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt,
                    CustomerName = r.Appointment!.Customer != null
                        ? r.Appointment.Customer.FullName
                        : "Khách hàng",
                    ServiceName = r.Appointment.Service != null
                        ? r.Appointment.Service.Name
                        : "Dịch vụ",
                    StaffName = r.Appointment.Staff != null && r.Appointment.Staff.User != null
                        ? r.Appointment.Staff.User.FullName
                        : "Stylist"
                })
                .ToListAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(result));
        }

        // GET: api/reviews/service/{serviceId} - Đánh giá theo dịch vụ
        [HttpGet("service/{serviceId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByService(Guid serviceId)
        {
            var reviews = await _reviewRepo.FindAsync(
                r => r.Appointment != null && r.Appointment.ServiceId == serviceId,
                r => r.Appointment!,
                r => r.Appointment!.Customer!);

            var result = reviews.Select(r => new
            {
                r.Id,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                CustomerName = r.Appointment?.Customer?.FullName ?? "Khách hàng"
            });

            return Ok(ApiResponse<IEnumerable<object>>.Ok(result));
        }

        // GET: api/reviews/staff/{staffId} - Đánh giá theo stylist
        [HttpGet("staff/{staffId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByStaff(Guid staffId)
        {
            var reviews = await _reviewRepo.FindAsync(
                r => r.Appointment != null && r.Appointment.StaffId == staffId,
                r => r.Appointment!,
                r => r.Appointment!.Customer!);

            var result = reviews.Select(r => new
            {
                r.Id,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                CustomerName = r.Appointment?.Customer?.FullName ?? "Khách hàng",
                ServiceName = r.Appointment?.Service?.Name ?? "Dịch vụ"
            });

            return Ok(ApiResponse<IEnumerable<object>>.Ok(result));
        }

        // GET: api/reviews/appointment/{appointmentId} - Đánh giá của 1 lịch hẹn
        [HttpGet("appointment/{appointmentId:guid}")]
        [Authorize]
        public async Task<IActionResult> GetByAppointment(Guid appointmentId)
        {
            var appointments = await _apptRepo.FindAsync(
                a => a.Id == appointmentId,
                a => a.Customer!);
            var appt = appointments.FirstOrDefault();

            if (appt == null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy lịch hẹn"));

            var userId = User.GetId();
            var role = User.GetRole();

            if (role == Roles.Customer && appt.CustomerId != userId)
                return Forbid();

            var review = (await _reviewRepo.FindAsync(
                r => r.AppointmentId == appointmentId)).FirstOrDefault();

            if (review == null)
                return Ok(ApiResponse<object>.Ok(new { hasReview = false }));

            return Ok(ApiResponse<object>.Ok(new
            {
                hasReview = true,
                review.Id,
                review.Rating,
                review.Comment
            }));
        }

        // POST: api/reviews - Tạo đánh giá mới
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create([FromBody] CreateReviewDto dto)
        {
            if (dto.Rating < 1 || dto.Rating > 5)
                return BadRequest(ApiResponse<object>.Fail("Rating phải từ 1 đến 5 sao"));

            var userId = User.GetId();

            // Lấy lịch hẹn
            var appt = await _apptRepo.GetByIdAsync(dto.AppointmentId);
            if (appt == null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy lịch hẹn"));

            // Kiểm tra quyền: chỉ khách hàng của lịch hẹn mới được đánh giá
            if (appt.CustomerId != userId)
                return Forbid();

            // Kiểm tra lịch hẹn đã hoàn thành chưa
            if (appt.Status != AppointmentStatus.Completed)
                return BadRequest(ApiResponse<object>.Fail("Chỉ có thể đánh giá khi lịch hẹn đã hoàn thành"));

            // Kiểm tra đã đánh giá chưa
            var existingReview = (await _reviewRepo.FindAsync(
                r => r.AppointmentId == dto.AppointmentId)).FirstOrDefault();

            if (existingReview != null)
                return BadRequest(ApiResponse<object>.Fail("Bạn đã đánh giá lịch hẹn này rồi"));

            var review = new Review
            {
                AppointmentId = dto.AppointmentId,
                CustomerId = userId,
                Rating = dto.Rating,
                Comment = dto.Comment?.Trim()
            };

            await _reviewRepo.AddAsync(review);
            await _reviewRepo.SaveChangesAsync();

            return Ok(ApiResponse<object>.Ok(new { review.Id, review.Rating }, "Cảm ơn bạn đã đánh giá!"));
        }
    }

    public class CreateReviewDto
    {
        public Guid AppointmentId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
    }
}

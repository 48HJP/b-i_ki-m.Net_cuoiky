using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "AdminOnly")]
    public class PaymentsController : ControllerBase
    {
        private readonly SalonDbContext _ctx;

        public PaymentsController(SalonDbContext ctx) => _ctx = ctx;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var payments = await _ctx.Payments
                .AsNoTracking()
                .Include(p => p.Appointment)
                    .ThenInclude(a => a!.Service)
                .Include(p => p.Appointment)
                    .ThenInclude(a => a!.Customer)
                .OrderByDescending(p => p.PaidAt)
                .Select(p => new
                {
                    p.Id,
                    p.AppointmentId,
                    BookingCode = p.Appointment.BookingCode,
                    CustomerName = p.Appointment.IsGuestBooking
                        ? (p.Appointment.GuestName ?? "Khách")
                        : (p.Appointment.Customer != null
                            ? p.Appointment.Customer.FullName
                            : "Khách"),
                    ServiceName = p.Appointment.Service.Name,
                    p.Amount,
                    p.Method,
                    p.Status,
                    p.PaidAt
                })
                .ToListAsync();

            return Ok(ApiResponse<IEnumerable<object>>.Ok(payments));
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            var paid = await _ctx.Payments
                .AsNoTracking()
                .Where(p => p.Status == "Paid" && p.PaidAt >= monthStart)
                .ToListAsync();

            return Ok(ApiResponse<object>.Ok(new
            {
                TotalThisMonth = paid.Sum(p => p.Amount),
                CountThisMonth = paid.Count,
                TotalAll = await _ctx.Payments
                    .AsNoTracking()
                    .Where(p => p.Status == "Paid")
                    .SumAsync(p => p.Amount)
            }));
        }
    }
}

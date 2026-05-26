using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.DTOs.Services;
using HairSalonVN.Database.Entities;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceService _svc;
        public ServicesController(IServiceService svc) => _svc = svc;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var services = await _svc.GetAllActiveAsync();
            var result = services.Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.ImageUrl,
                s.Price,
                s.DurationMinutes,
                s.IsActive
            });
            return Ok(ApiResponse<IEnumerable<object>>.Ok(result));
        }

        [HttpGet("by-service/{serviceId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByService(Guid serviceId)
        {
            var r = await _svc.GetByServiceStaffAsync(serviceId);
            return Ok(ApiResponse<IEnumerable<object>>.Ok(r));
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(Guid id)
        {
            var r = await _svc.GetByIdAsync(id);
            return r is null
                ? NotFound(ApiResponse<object>.Fail("Không tìm thấy dịch vụ"))
                : Ok(ApiResponse<Service>.Ok(r));
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Create([FromBody] ServiceCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var r = await _svc.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = r.Id }, ApiResponse<Service>.Ok(r));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Update(
            Guid id, [FromBody] ServiceUpdateDto dto)
        {
            var r = await _svc.UpdateAsync(id, dto);
            return r.Success ? Ok(r) : BadRequest(r);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _svc.SoftDeleteAsync(id);
            return Ok(ApiResponse<object>.Ok(null, "Đã xoá dịch vụ"));
        }
    }
}

namespace HairSalonVN.API.Services.DTOs.Services
{
    public class ServiceCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
    }

    public class ServiceUpdateDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
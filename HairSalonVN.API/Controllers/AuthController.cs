using HairSalonVN.API.Extensions;
using HairSalonVN.API.Services.DTOs.Auth;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HairSalonVN.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) => _auth = auth;

        [HttpPost("register")]
        [ProducesResponseType(typeof(ApiResponse<TokenDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse<object>.Fail(
                    ModelState.Values.SelectMany(v => v.Errors)
                              .Select(e => e.ErrorMessage).ToList()));
            var result = await _auth.RegisterAsync(dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _auth.LoginAsync(dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenDto dto)
        {
            var result = await _auth.RefreshTokenAsync(dto.RefreshToken);
            return result.Success ? Ok(result) : Unauthorized(result);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenDto dto)
        {
            await _auth.RevokeTokenAsync(dto.RefreshToken);
            return Ok(ApiResponse<object>.Ok(null, "Đăng xuất thành công"));
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var user = await _auth.GetUserByIdAsync(User.GetId());
            if (user is null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản"));

            return Ok(ApiResponse<object>.Ok(new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.Role,
                user.Phone
            }));
        }
    }

}

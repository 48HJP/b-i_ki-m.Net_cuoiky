using HairSalonVN.API.Helpers;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.DTOs.Auth;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.API.Services.Repositories.Interfaces;
using HairSalonVN.Database.Constants;
using HairSalonVN.Database.Entities;

namespace HairSalonVN.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly IRepository<User> _userRepo;
        private readonly IRepository<RefreshToken> _rtRepo;
        private readonly JwtHelper _jwt;
        private readonly IConfiguration _cfg;

        public AuthService(IRepository<User> u, IRepository<RefreshToken> r,
                           JwtHelper jwt, IConfiguration cfg)
        { _userRepo = u; _rtRepo = r; _jwt = jwt; _cfg = cfg; }

        // ── Register ──────────────────────────────────────────────
        public async Task<ApiResponse<TokenDto>> RegisterAsync(RegisterDto dto)
        {
            var exists = await _userRepo.AnyAsync(
                u => u.Email == dto.Email.ToLower());
            if (exists)
                return ApiResponse<TokenDto>.Fail("Email đã được sử dụng");

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.ToLower().Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Phone = dto.Phone,
                Role = Roles.Customer,
            };
            await _userRepo.AddAsync(user);
            await _userRepo.SaveChangesAsync();

            return await IssueTokensAsync(user, "Đăng ký thành công");
        }

        // ── Login ─────────────────────────────────────────────────
        public async Task<ApiResponse<TokenDto>> LoginAsync(LoginDto dto)
        {
            var users = await _userRepo.FindAsync(
                u => u.Email == dto.Email.ToLower() && u.IsActive);
            var user = users.FirstOrDefault();

            if (user is null ||
                !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return ApiResponse<TokenDto>.Fail(
                    "Email hoặc mật khẩu không đúng");

            return await IssueTokensAsync(user, "Đăng nhập thành công");
        }

        // ── Refresh Token (Rotation Strategy) ────────────────────
        public async Task<ApiResponse<TokenDto>> RefreshTokenAsync(string token)
        {
            var tokens = await _rtRepo.FindAsync(
                r => r.Token == token && !r.IsRevoked);
            var stored = tokens.FirstOrDefault();

            if (stored is null || stored.ExpiresAt < DateTime.UtcNow)
                return ApiResponse<TokenDto>.Fail(
                    "Refresh token không hợp lệ hoặc đã hết hạn");

            // Revoke token cũ
            stored.IsRevoked = true;
            _rtRepo.Update(stored);

            var user = await _userRepo.GetByIdAsync(stored.UserId);
            return await IssueTokensAsync(user!, "Token đã được làm mới");
        }

        // ── Logout ────────────────────────────────────────────────
        public async Task RevokeTokenAsync(string token)
        {
            var tokens = await _rtRepo.FindAsync(r => r.Token == token);
            var stored = tokens.FirstOrDefault();
            if (stored is null) return;
            stored.IsRevoked = true;
            _rtRepo.Update(stored);
            await _rtRepo.SaveChangesAsync();
        }

        public Task<User?> GetUserByIdAsync(Guid id) => _userRepo.GetByIdAsync(id);

        // ── Private: Issue Access + Refresh Token ─────────────────
        private async Task<ApiResponse<TokenDto>> IssueTokensAsync(
            User user, string msg)
        {
            var accessToken = _jwt.GenerateAccessToken(user);
            var refreshToken = _jwt.GenerateRefreshToken();
            var days = int.Parse(
                _cfg["JwtSettings:RefreshTokenExpiryDays"]!);

            await _rtRepo.AddAsync(new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(days),
            });
            await _rtRepo.SaveChangesAsync();

            return ApiResponse<TokenDto>.Ok(new TokenDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                FullName = user.FullName,
                Role = user.Role,
                ExpiresAt = DateTime.UtcNow.AddMinutes(
                    int.Parse(_cfg["JwtSettings:AccessTokenExpiryMinutes"]!)),
            }, msg);
        }
    }

}

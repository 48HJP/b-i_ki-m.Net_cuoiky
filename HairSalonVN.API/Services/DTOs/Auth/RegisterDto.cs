using System.ComponentModel.DataAnnotations;

namespace HairSalonVN.API.Services.DTOs.Auth
{
    public class RegisterDto
    {
        [Required(ErrorMessage = "Họ tên không được trống")]
        [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*\d).+$",
            ErrorMessage = "Cần ít nhất 1 chữ hoa và 1 chữ số")]
        public string Password { get; set; } = string.Empty;

        [Compare("Password", ErrorMessage = "Xác nhận mật khẩu không khớp")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;
    }

}

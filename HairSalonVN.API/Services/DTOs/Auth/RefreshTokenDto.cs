using System.ComponentModel.DataAnnotations;

namespace HairSalonVN.API.Services.DTOs.Auth
{
    public class RefreshTokenDto
    {
        [Required] public string RefreshToken { get; set; } = string.Empty;
    }

}

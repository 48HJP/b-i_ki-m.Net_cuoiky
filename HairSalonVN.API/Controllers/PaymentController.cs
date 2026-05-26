using HairSalonVN.API.Services.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace HairSalonVN.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    public static readonly string MoMoPhone = "0966985404";
    public static readonly string MoMoName = "Nguyễn Minh Nhật";

    [HttpGet("momo-qr")]
    [AllowAnonymous]
    public IActionResult GetMoMoQR([FromQuery] decimal? amount = null)
    {
        var qrUrl = $"https://nhantien.momo.vn/{MoMoPhone}";
        if (amount.HasValue && amount.Value > 0)
        {
            qrUrl = $"https://nhantien.momo.vn/{MoMoPhone}?a={amount.Value:0}&am={amount.Value:0}";
        }

        using var qr = new QRCodeGenerator();
        var data = qr.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.M);
        using var img = new PngByteQRCode(data);
        var bytes = img.GetGraphic(5);
        var base64 = Convert.ToBase64String(bytes);
        return Ok(ApiResponse<object>.Ok(new
        {
            phone = MoMoPhone,
            name = MoMoName,
            qrBase64 = $"data:image/png;base64,{base64}",
            amount = amount
        }));
    }
}

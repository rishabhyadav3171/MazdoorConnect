using MazdoorConnect.Api.Services;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IWebHostEnvironment _env;

    public AuthController(IAuthService auth, IWebHostEnvironment env)
    {
        _auth = auth;
        _env = env;
    }

    [HttpPost("send-otp")]
    public async Task<ActionResult<SendOtpResponse>> SendOtp(SendOtpRequest request)
    {
        var (success, message, otp) = await _auth.SendOtpAsync(request);

        if (!success)
            return BadRequest(new ApiError { Message = message });

        return Ok(new SendOtpResponse
        {
            Message = message,
            DevOtp = _env.IsDevelopment() ? otp : null
        });
    }

    [HttpPost("verify-otp")]
    public async Task<ActionResult<AuthResponse>> VerifyOtp(VerifyOtpRequest request)
    {
        var (result, error) = await _auth.VerifyOtpAsync(request);

        if (result is null)
            return BadRequest(new ApiError { Message = error ?? "लॉगिन नहीं हो पाया।" });

        return Ok(result);
    }

    // Token सही चल रहा है या नहीं, यह जाँचने के लिए
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            UserId = User.FindFirst("sub")?.Value,
            Role = User.FindFirst("role")?.Value,
            Mobile = User.FindFirst("mobile")?.Value
        });
    }
}
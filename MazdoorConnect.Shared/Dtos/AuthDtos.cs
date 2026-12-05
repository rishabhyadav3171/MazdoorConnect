using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MazdoorConnect.Shared.Dtos;

public class SendOtpRequest
{
    public string MobileNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class SendOtpResponse
{
    public string Message { get; set; } = string.Empty;
    public string? DevOtp { get; set; }   // sirf Development me bharega
}

public class VerifyOtpRequest
{
    public string MobileNumber { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int UserId { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class ApiError
{
    public string Message { get; set; } = string.Empty;
}

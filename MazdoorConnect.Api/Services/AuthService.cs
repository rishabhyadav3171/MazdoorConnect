using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MazdoorConnect.Api.Data;
using MazdoorConnect.Api.Entities;
using MazdoorConnect.Shared.Constants;
using MazdoorConnect.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Services;

public interface IAuthService
{
    Task<(bool Success, string Message, string? Otp)> SendOtpAsync(SendOtpRequest request);
    Task<(AuthResponse? Result, string? Error)> VerifyOtpAsync(VerifyOtpRequest request);
}

public class AuthService : IAuthService
{
    private const int OtpValidMinutes = 5;
    private const int MaxFailedAttempts = 5;
    private const int MaxOtpIn10Minutes = 3;

    private static readonly Regex MobileRegex = new(@"^[6-9]\d{9}$");

    private readonly AppDbContext _db;
    private readonly ISmsSender _sms;
    private readonly ITokenService _tokens;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, ISmsSender sms, ITokenService tokens, IConfiguration config)
    {
        _db = db;
        _sms = sms;
        _tokens = tokens;
        _config = config;
    }

    public async Task<(bool Success, string Message, string? Otp)> SendOtpAsync(SendOtpRequest request)
    {
        if (!MobileRegex.IsMatch(request.MobileNumber))
            return (false, "सही 10 अंकों का मोबाइल नंबर डालें।", null);

        if (!IsValidRole(request.Role))
            return (false, "रोल सही नहीं है।", null);

        // Spam रोकना: 10 मिनट में 3 से ज़्यादा OTP नहीं
        var since = DateTime.UtcNow.AddMinutes(-10);
        var recentCount = await _db.OtpRequests
            .CountAsync(o => o.MobileNumber == request.MobileNumber && o.CreatedAt > since);

        if (recentCount >= MaxOtpIn10Minutes)
            return (false, "बहुत ज़्यादा OTP माँगे गए। 10 मिनट बाद कोशिश करें।", null);

        // पुराने बिना-इस्तेमाल OTP बंद कर दो
        await _db.OtpRequests
            .Where(o => o.MobileNumber == request.MobileNumber && !o.IsUsed)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsUsed, true));

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        _db.OtpRequests.Add(new OtpRequest
        {
            MobileNumber = request.MobileNumber,
            OtpHash = Hash(request.MobileNumber, otp),
            ExpiresAt = DateTime.UtcNow.AddMinutes(OtpValidMinutes),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        await _sms.SendOtpAsync(request.MobileNumber, otp);

        return (true, "OTP भेज दिया गया है।", otp);
    }

    public async Task<(AuthResponse? Result, string? Error)> VerifyOtpAsync(VerifyOtpRequest request)
    {
        if (!MobileRegex.IsMatch(request.MobileNumber) || !IsValidRole(request.Role))
            return (null, "जानकारी सही नहीं है।");

        var otpRow = await _db.OtpRequests
            .Where(o => o.MobileNumber == request.MobileNumber
                        && !o.IsUsed
                        && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if (otpRow is null)
            return (null, "OTP की समय सीमा खत्म हो गई। नया OTP माँगें।");

        var enteredHash = Hash(request.MobileNumber, request.Otp);
        var isCorrect = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(enteredHash),
            Encoding.UTF8.GetBytes(otpRow.OtpHash));

        if (!isCorrect)
        {
            otpRow.FailedAttempts++;
            if (otpRow.FailedAttempts >= MaxFailedAttempts)
                otpRow.IsUsed = true;   // 5 गलतियों के बाद OTP बेकार
            await _db.SaveChangesAsync();
            return (null, "OTP गलत है।");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.MobileNumber == request.MobileNumber);

        if (user is null)
        {
            user = new User { MobileNumber = request.MobileNumber, Role = request.Role };
            _db.Users.Add(user);
        }
        else if (!user.IsActive)
        {
            return (null, "यह खाता बंद है।");
        }

        otpRow.IsUsed = true;
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _tokens.CreateToken(user);

        return (new AuthResponse
        {
            Token = token,
            Role = user.Role,
            UserId = user.UserId,
            ExpiresAt = expiresAt
        }, null);
    }

    private static bool IsValidRole(string role) => role == Roles.Worker || role == Roles.Builder;

    private string Hash(string mobile, string otp)
    {
        var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"]!);
        using var hmac = new HMACSHA256(key);
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{mobile}:{otp}"));
        return Convert.ToHexString(bytes);
    }
}
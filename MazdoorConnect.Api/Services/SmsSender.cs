
namespace MazdoorConnect.Api.Services;

public interface ISmsSender
{
    Task SendOtpAsync(string mobileNumber, string otp);
}

// Development ke liye: OTP SMS ki jagah console me print hota hai.
// Baad me MSG91 ke liye alag class banakar sirf Program.cs me badal denge.
public class ConsoleSmsSender : ISmsSender
{
    private readonly ILogger<ConsoleSmsSender> _logger;

    public ConsoleSmsSender(ILogger<ConsoleSmsSender> logger)
    {
        _logger = logger;
    }

    public Task SendOtpAsync(string mobileNumber, string otp)
    {
        _logger.LogWarning("DEV SMS -> {Mobile} ka OTP: {Otp}", mobileNumber, otp);
        return Task.CompletedTask;
    }
}
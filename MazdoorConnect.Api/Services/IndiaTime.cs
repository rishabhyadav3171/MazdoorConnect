namespace MazdoorConnect.Api.Services;

public static class IndiaTime
{
    // India UTC se 5 ghante 30 minute aage hai
    public static DateTime Now => DateTime.UtcNow.AddHours(5).AddMinutes(30);

    public static DateTime Today => Now.Date;

    // UTC me saved samay "aaj" (India ke hisaab se) ka hai ya nahi
    public static bool IsToday(DateTime? utcTime) =>
        utcTime is not null && utcTime.Value.AddHours(5).AddMinutes(30).Date == Today;
}
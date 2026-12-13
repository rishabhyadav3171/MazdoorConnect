using MazdoorConnect.Shared.Constants;

namespace MazdoorConnect.Web.Services;

public static class StatusText
{
    public static string Job(string status) => status switch
    {
        JobStatus.Open => "खुला",
        JobStatus.InProgress => "चल रहा है",
        JobStatus.Completed => "पूरा हुआ",
        JobStatus.Cancelled => "रद्द",
        _ => status
    };

    public static string Application(string status) => status switch
    {
        ApplicationStatus.Applied => "आवेदन किया",
        ApplicationStatus.Selected => "चुन लिया गया",
        ApplicationStatus.Rejected => "इस बार नहीं चुना गया",
        _ => status
    };
}
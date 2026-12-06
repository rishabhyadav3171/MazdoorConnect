using System.Net.Http.Json;
using MazdoorConnect.Shared.Dtos;

namespace MazdoorConnect.Web.Services;

public static class HttpHelpers
{
    public const string NetworkError = "इंटरनेट या सर्वर की दिक्कत है। दोबारा कोशिश करें।";

    // Ek hi jagah: request bhejo, error aaye to API ka message padho, nahi to data lautao
    public static async Task<(T? Data, string? Error)> SendAsync<T>(Func<Task<HttpResponseMessage>> call)
    {
        try
        {
            var response = await call();

            if (!response.IsSuccessStatusCode)
                return (default, await ReadErrorAsync(response));

            return (await response.Content.ReadFromJsonAsync<T>(), null);
        }
        catch (HttpRequestException)
        {
            return (default, NetworkError);
        }
    }

    public static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            return error?.Message ?? NetworkError;
        }
        catch
        {
            return NetworkError;
        }
    }
}
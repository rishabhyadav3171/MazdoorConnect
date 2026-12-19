using System.Net.Http.Json;
using MazdoorConnect.Shared.Dtos;

namespace MazdoorConnect.Web.Services;

public class RatingService
{
    private readonly HttpClient _http;

    public RatingService(HttpClient http)
    {
        _http = http;
    }

    public Task<(List<RatingTaskDto>? Data, string? Error)> GetPendingAsync() =>
        HttpHelpers.SendAsync<List<RatingTaskDto>>(() => _http.GetAsync("api/ratings/pending"));

    public Task<(MyRatingsDto? Data, string? Error)> GetReceivedAsync() =>
        HttpHelpers.SendAsync<MyRatingsDto>(() => _http.GetAsync("api/ratings/received"));

    // Kamyab hone par null lautata hai, nahi to error ka message
    public async Task<string?> SubmitAsync(CreateRatingRequest request)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/ratings", request);

            return response.IsSuccessStatusCode
                ? null
                : await HttpHelpers.ReadErrorAsync(response);
        }
        catch (HttpRequestException)
        {
            return HttpHelpers.NetworkError;
        }
    }
}
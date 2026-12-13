using MazdoorConnect.Shared.Dtos;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MazdoorConnect.Web.Services;

public class WorkerService
{
    private readonly HttpClient _http;

    public WorkerService(HttpClient http)
    {
        _http = http;
    }

    public async Task<(List<SkillDto>? Skills, string? Error)> GetSkillsAsync()
    {
        try
        {
            var skills = await _http.GetFromJsonAsync<List<SkillDto>>("api/skills");
            return (skills ?? new(), null);
        }
        catch (HttpRequestException)
        {
            return (null, HttpHelpers.NetworkError);
        }
    }

    // (null, null) ka matlab: koi error nahi, bas profile abhi bani nahi hai
    public async Task<(WorkerProfileDto? Profile, string? Error)> GetProfileAsync()
    {
        try
        {
            var response = await _http.GetAsync("api/workers/profile");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, null);

            if (!response.IsSuccessStatusCode)
                return (null, await HttpHelpers.ReadErrorAsync(response));

            return (await response.Content.ReadFromJsonAsync<WorkerProfileDto>(), null);
        }
        catch (HttpRequestException)
        {
            return (null, HttpHelpers.NetworkError);
        }
    }

    public Task<(WorkerProfileDto? Profile, string? Error)> SaveProfileAsync(SaveWorkerProfileRequest request) =>
        HttpHelpers.SendAsync<WorkerProfileDto>(() => _http.PutAsJsonAsync("api/workers/profile", request));

    public Task<(WorkerProfileDto? Profile, string? Error)> SetAvailabilityAsync(bool isAvailable) =>
        HttpHelpers.SendAsync<WorkerProfileDto>(() =>
            _http.PutAsJsonAsync("api/workers/availability", new SetAvailabilityRequest { IsAvailable = isAvailable }));

    public Task<(List<NearbyJobDto>? Data, string? Error)> GetNearbyJobsAsync(int radiusKm) =>
        HttpHelpers.SendAsync<List<NearbyJobDto>>(() => _http.GetAsync($"api/jobs/nearby?radiusKm={radiusKm}"));

    public Task<(MyApplicationDto? Data, string? Error)> ApplyAsync(int jobId) =>
        HttpHelpers.SendAsync<MyApplicationDto>(() => _http.PostAsync($"api/jobs/{jobId}/apply", null));

    public Task<(List<MyApplicationDto>? Data, string? Error)> GetMyApplicationsAsync() =>
        HttpHelpers.SendAsync<List<MyApplicationDto>>(() => _http.GetAsync("api/jobs/applied"));
}
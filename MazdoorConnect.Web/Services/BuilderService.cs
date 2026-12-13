using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using MazdoorConnect.Shared.Dtos;


namespace MazdoorConnect.Web.Services;

public class BuilderService
{
    private readonly HttpClient _http;

    public BuilderService(HttpClient http)
    {
        _http = http;
    }

    // (null, null) ka matlab: error nahi, bas profile abhi bani nahi
    public async Task<(BuilderProfileDto? Profile, string? Error)> GetProfileAsync()
    {
        try
        {
            var response = await _http.GetAsync("api/builders/profile");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, null);

            if (!response.IsSuccessStatusCode)
                return (null, await HttpHelpers.ReadErrorAsync(response));

            return (await response.Content.ReadFromJsonAsync<BuilderProfileDto>(), null);
        }
        catch (HttpRequestException)
        {
            return (null, HttpHelpers.NetworkError);
        }
    }

    public Task<(BuilderProfileDto? Data, string? Error)> SaveProfileAsync(SaveBuilderProfileRequest request) =>
        HttpHelpers.SendAsync<BuilderProfileDto>(() => _http.PutAsJsonAsync("api/builders/profile", request));

    public Task<(JobDto? Data, string? Error)> CreateJobAsync(CreateJobRequest request) =>
        HttpHelpers.SendAsync<JobDto>(() => _http.PostAsJsonAsync("api/jobs", request));

    public Task<(List<JobDto>? Data, string? Error)> GetMyJobsAsync() =>
        HttpHelpers.SendAsync<List<JobDto>>(() => _http.GetAsync("api/jobs"));

    public Task<(List<ApplicantDto>? Data, string? Error)> GetApplicantsAsync(int jobId) =>
        HttpHelpers.SendAsync<List<ApplicantDto>>(() => _http.GetAsync($"api/jobs/{jobId}/applicants"));

    public Task<(List<ApplicantDto>? Data, string? Error)> SelectWorkerAsync(int jobId, int applicationId) =>
        HttpHelpers.SendAsync<List<ApplicantDto>>(() =>
            _http.PostAsJsonAsync($"api/jobs/{jobId}/select-worker", new SelectWorkerRequest { ApplicationId = applicationId }));

    public Task<(JobDto? Data, string? Error)> CompleteJobAsync(int jobId) =>
        HttpHelpers.SendAsync<JobDto>(() => _http.PutAsync($"api/jobs/{jobId}/complete", null));

    public Task<(List<NearbyWorkerDto>? Data, string? Error)> FindWorkersAsync(
        double lat, double lng, int? skillId, int radiusKm)
    {
        // InvariantCulture zaroori hai, warna kuch device par 28.5 ki jagah 28,5 ban sakta hai
        var url = $"api/workers/nearby?lat={lat.ToString(CultureInfo.InvariantCulture)}"
                + $"&lng={lng.ToString(CultureInfo.InvariantCulture)}&radiusKm={radiusKm}";

        if (skillId is not null)
            url += $"&skillId={skillId}";

        return HttpHelpers.SendAsync<List<NearbyWorkerDto>>(() => _http.GetAsync(url));
    }
}
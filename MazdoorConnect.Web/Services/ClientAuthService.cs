using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using MazdoorConnect.Shared.Dtos;

namespace MazdoorConnect.Web.Services;

public class ClientAuthService
{
    private const string NetworkError = "इंटरनेट या सर्वर की दिक्कत है। दोबारा कोशिश करें।";

    private readonly HttpClient _http;
    private readonly ILocalStorageService _storage;
    private readonly JwtAuthStateProvider _stateProvider;

    public ClientAuthService(HttpClient http, ILocalStorageService storage, JwtAuthStateProvider stateProvider)
    {
        _http = http;
        _storage = storage;
        _stateProvider = stateProvider;
    }

    public async Task<(SendOtpResponse? Result, string? Error)> SendOtpAsync(string mobile, string role)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/send-otp",
                new SendOtpRequest { MobileNumber = mobile, Role = role });

            if (!response.IsSuccessStatusCode)
                return (null, await ReadErrorAsync(response));

            return (await response.Content.ReadFromJsonAsync<SendOtpResponse>(), null);
        }
        catch (HttpRequestException)
        {
            return (null, NetworkError);
        }
    }

    public async Task<(AuthResponse? Result, string? Error)> VerifyOtpAsync(string mobile, string otp, string role)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/verify-otp",
                new VerifyOtpRequest { MobileNumber = mobile, Otp = otp, Role = role });

            if (!response.IsSuccessStatusCode)
                return (null, await ReadErrorAsync(response));

            var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (result is null)
                return (null, NetworkError);

            await _storage.SetItemAsStringAsync(JwtAuthStateProvider.TokenKey, result.Token);
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
            _stateProvider.NotifyStateChanged();

            return (result, null);
        }
        catch (HttpRequestException)
        {
            return (null, NetworkError);
        }
    }

    public async Task LogoutAsync()
    {
        await _storage.RemoveItemAsync(JwtAuthStateProvider.TokenKey);
        _http.DefaultRequestHeaders.Authorization = null;
        _stateProvider.NotifyStateChanged();
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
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
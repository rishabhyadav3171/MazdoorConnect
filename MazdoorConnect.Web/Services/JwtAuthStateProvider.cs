using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;

namespace MazdoorConnect.Web.Services;

public class JwtAuthStateProvider : AuthenticationStateProvider
{
    public const string TokenKey = "authToken";

    private readonly ILocalStorageService _storage;
    private readonly HttpClient _http;

    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    public JwtAuthStateProvider(ILocalStorageService storage, HttpClient http)
    {
        _storage = storage;
        _http = http;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _storage.GetItemAsStringAsync(TokenKey);

        if (string.IsNullOrWhiteSpace(token))
            return Anonymous;

        var claims = ParseClaims(token).ToList();

        // Token की समय सीमा जाँचो
        var exp = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
        if (exp is not null && DateTimeOffset.FromUnixTimeSeconds(long.Parse(exp)) < DateTimeOffset.UtcNow)
        {
            await _storage.RemoveItemAsync(TokenKey);
            return Anonymous;
        }

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var identity = new ClaimsIdentity(claims, "jwt", nameType: "sub", roleType: "role");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public void NotifyStateChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    // JWT का बीच वाला हिस्सा (payload) Base64 में होता है, उसे पढ़कर claims निकालते हैं
    private static IEnumerable<Claim> ParseClaims(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');

        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "="; break;
        }

        var json = Convert.FromBase64String(payload);
        var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

        foreach (var pair in values)
        {
            if (pair.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in pair.Value.EnumerateArray())
                    yield return new Claim(pair.Key, item.ToString());
            }
            else
            {
                yield return new Claim(pair.Key, pair.Value.ToString());
            }
        }
    }
}
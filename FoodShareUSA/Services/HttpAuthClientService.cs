using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpAuthClientService(HttpClient httpClient, ITokenStore tokenStore) : IAuthClientService
{
    public async Task<AuthResponseDto?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/login",
            new LoginRequestDto(email, password),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            return null;
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);
        return auth;
    }

    public async Task<RegisterResponseDto?> RegisterAsync(
        string email,
        string password,
        string? displayName = null,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/register",
            new RegisterRequestDto(email, password, displayName),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<RegisterResponseDto>(cancellationToken);
    }

    public async Task<AuthResponseDto?> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var refreshToken = await tokenStore.GetRefreshTokenAsync();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/refresh",
            new { RefreshToken = refreshToken },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            await tokenStore.ClearAsync();
            return null;
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            await tokenStore.ClearAsync();
            return null;
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);
        return auth;
    }
}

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
        string? role = null,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/register",
            new RegisterRequestDto(email, password, displayName, role),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await ReadRegistrationErrorAsync(response, cancellationToken));
        }

        return await response.Content.ReadFromJsonAsync<RegisterResponseDto>(cancellationToken);
    }

    private static async Task<string> ReadRegistrationErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await System.Text.Json.JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("errors", out var errors)
                && errors.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var messages = errors.EnumerateArray().Select(error => error.GetString()).Where(text => !string.IsNullOrWhiteSpace(text));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                {
                    return joined;
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
        }

        return "Registration failed.";
    }

    public async Task<AuthResponseDto?> AddRoleAsync(string role, CancellationToken cancellationToken = default)
    {
        var accessToken = await tokenStore.GetAccessTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/roles") { Content = JsonContent.Create(new { Role = role }) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await ReadRegistrationErrorAsync(response, cancellationToken));
        }

        // The roles live in the access token, so sign in again with the refresh token to pick up the new one.
        return await RefreshAsync(cancellationToken);
    }

    public async Task<string?> RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/auth/forgot-password", new { Email = email }, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = await System.Text.Json.JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        return document.RootElement.TryGetProperty("resetCode", out var code) && code.ValueKind == System.Text.Json.JsonValueKind.String
            ? code.GetString()
            : null;
    }

    public async Task ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/reset-password",
            new { Email = email, Code = code, NewPassword = newPassword },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await ReadRegistrationErrorAsync(response, cancellationToken);
            throw new InvalidOperationException(error == "Registration failed." ? "Password reset failed." : error);
        }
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

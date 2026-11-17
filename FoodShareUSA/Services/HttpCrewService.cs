using System.Net;
using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpCrewService(HttpClient httpClient) : ICrewService
{
    public async Task<IReadOnlyList<CrewDto>> GetCrewsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<CrewDto[]>("api/crews", cancellationToken) ?? [];

    public async Task<CrewDto> CreateCrewAsync(string name, IReadOnlyList<string> members, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/crews", new { Name = name, Members = members }, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(response.StatusCode == HttpStatusCode.Conflict
                ? "A crew with that name already exists."
                : $"The crew could not be created ({(int)response.StatusCode}). {body}", null, response.StatusCode);
        }

        return (await response.Content.ReadFromJsonAsync<CrewDto>(cancellationToken: cancellationToken))!;
    }

    public async Task DeleteCrewAsync(Guid crewId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync($"api/crews/{crewId:D}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

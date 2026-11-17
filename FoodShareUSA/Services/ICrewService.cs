using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface ICrewService
{
    Task<IReadOnlyList<CrewDto>> GetCrewsAsync(CancellationToken cancellationToken = default);

    Task<CrewDto> CreateCrewAsync(string name, IReadOnlyList<string> members, CancellationToken cancellationToken = default);

    Task DeleteCrewAsync(Guid crewId, CancellationToken cancellationToken = default);
}

using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IAuthClientService
{
    Task<AuthResponseDto?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<RegisterResponseDto?> RegisterAsync(string email, string password, string? displayName = null, CancellationToken cancellationToken = default);

    Task<AuthResponseDto?> RefreshAsync(CancellationToken cancellationToken = default);
}

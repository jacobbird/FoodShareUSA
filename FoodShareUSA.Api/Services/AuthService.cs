using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FoodShareUSA.Api.Services;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    AppDbContext dbContext,
    IConfiguration configuration) : IAuthService
{
    public async Task<(bool Succeeded, string UserId, string Email, string ConfirmationToken, string[] Errors)> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
        {
            return (false, string.Empty, request.Email, string.Empty, ["Email is already registered."]);
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName,
            EmailConfirmed = false
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return (false, string.Empty, request.Email, string.Empty, result.Errors.Select(error => error.Description).ToArray());
        }

        // A comma-separated role (for example "Restaurant,Driver") gives the account several roles.
        var roles = (request.Role ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (roles.Count == 0)
        {
            roles.Add("User");
        }

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }

            await userManager.AddToRoleAsync(user, role);
        }

        if (roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase))
        {
            await CreateDonorCatalogEntryAsync(user, cancellationToken);
        }

        var confirmationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(Encoding.UTF8.GetBytes(confirmationToken));
        return (true, user.Id, user.Email ?? request.Email, encodedToken, []);
    }

    // Orders are owned by the donor whose catalog id equals the account id, so each donor needs a catalog entry.
    private async Task CreateDonorCatalogEntryAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(user.Id, out var donorId) || await dbContext.Restaurants.AnyAsync(donor => donor.Id == donorId, cancellationToken))
        {
            return;
        }

        dbContext.Restaurants.Add(new RestaurantCatalog
        {
            Id = donorId,
            Name = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email ?? "Food donor" : user.DisplayName.Trim(),
            Description = "New food donor.",
            Address = "Seattle, WA",
            Availability = "Hours not set",
            Latitude = 47.6062,
            Longitude = -122.3321
        });

        // New donors start with the same standard menu the other donors show.
        var standardMenu = await dbContext.MenuItems.AsNoTracking()
            .Where(item => dbContext.Restaurants.Any(donor => donor.Id == item.RestaurantId && donor.Name == "Community Kitchen"))
            .ToListAsync(cancellationToken);
        dbContext.MenuItems.AddRange(standardMenu.Select(item => item with { Id = Guid.NewGuid(), RestaurantId = donorId }));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> AddRoleAsync(string userId, string role, CancellationToken cancellationToken = default)
    {
        var normalized = role.Trim().Equals("Restaurant", StringComparison.OrdinalIgnoreCase) ? "Restaurant"
            : role.Trim().Equals("Driver", StringComparison.OrdinalIgnoreCase) ? "Driver"
            : null;
        if (normalized is null)
        {
            return (false, "Only the Restaurant (Food Donor) and Driver (Gleaner) roles can be added.");
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return (false, "Account not found.");
        }

        if (!await roleManager.RoleExistsAsync(normalized))
        {
            await roleManager.CreateAsync(new IdentityRole(normalized));
        }

        if (await userManager.IsInRoleAsync(user, normalized))
        {
            return (false, "Credentials have already been issued for this role.");
        }

        await userManager.AddToRoleAsync(user, normalized);

        if (normalized == "Restaurant")
        {
            await CreateDonorCatalogEntryAsync(user, cancellationToken);
        }

        return (true, string.Empty);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return null;
        }

        var signIn = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!signIn.Succeeded)
        {
            return null;
        }

        return await CreateTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.Token == refreshToken, cancellationToken);
        if (stored is null || !stored.IsActive)
        {
            return null;
        }

        var user = await userManager.FindByIdAsync(stored.UserId);
        if (user is null)
        {
            return null;
        }

        stored.RevokedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await CreateTokensAsync(user, cancellationToken);
    }

    public async Task<bool> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.Token == refreshToken, cancellationToken);
        if (stored is null || !stored.IsActive)
        {
            return false;
        }

        stored.RevokedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ConfirmEmailAsync(string userId, string token)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return false;
        }

        var decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
        var result = await userManager.ConfirmEmailAsync(user, decodedToken);
        return result.Succeeded;
    }

    public async Task<string?> CreatePasswordResetCodeAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(token));
    }

    public async Task<(bool Succeeded, string[] Errors)> ResetPasswordAsync(ResetPasswordRequest request)
    {
        const string invalid = "The reset code is invalid or has expired.";
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return (false, [invalid]);
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(Convert.FromBase64String(request.Code.Trim()));
        }
        catch (FormatException)
        {
            return (false, [invalid]);
        }

        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        return result.Succeeded
            ? (true, [])
            : (false, result.Errors.Select(error => error.Description).ToArray());
    }

    private async Task<AuthResponse> CreateTokensAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var accessTokenLifetimeMinutes = configuration.GetValue<int?>("Auth:AccessTokenMinutes") ?? 30;
        var refreshTokenLifetimeDays = configuration.GetValue<int?>("Auth:RefreshTokenDays") ?? 7;

        var accessTokenExpiresAt = DateTimeOffset.UtcNow.AddMinutes(accessTokenLifetimeMinutes);
        var accessToken = CreateAccessToken(user, roles, accessTokenExpiresAt);

        var refreshTokenValue = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var refreshTokenExpiresAt = DateTimeOffset.UtcNow.AddDays(refreshTokenLifetimeDays);

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            Token = refreshTokenValue,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = refreshTokenExpiresAt
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessTokenExpiresAt,
            refreshTokenValue,
            refreshTokenExpiresAt,
            user.Email ?? string.Empty,
            roles.ToArray());
    }

    private string CreateAccessToken(ApplicationUser user, IEnumerable<string> roles, DateTimeOffset expiresAt)
    {
        var issuer = configuration["Auth:Issuer"] ?? "FoodShareUSA.Api";
        var audience = configuration["Auth:Audience"] ?? "FoodShareUSA.Client";
        var signingKey = configuration["Auth:SigningKey"]
            ?? throw new InvalidOperationException("Auth:SigningKey is required.");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

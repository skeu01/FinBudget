using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Auth;

public interface IAuthenticationRepository
{
    Task<User?> FindUserByEmailAsync(EmailAddress email, CancellationToken cancellationToken);

    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> AddUserAsync(User user, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);

    Task<DateTimeOffset?> FindRefreshTokenFamilyCreatedAtAsync(Guid familyId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RefreshToken>> FindActiveRefreshTokensInFamilyAsync(
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task<bool> HasActiveRefreshTokenFamilyAsync(
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    Task<bool> SaveRefreshTokenRotationAsync(
        RefreshToken currentToken,
        RefreshToken replacementToken,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

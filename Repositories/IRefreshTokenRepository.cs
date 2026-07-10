using BasicAPI.Models;

namespace BasicAPI.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);

    Task<RefreshToken> CreateAsync(RefreshToken refreshToken);

    Task UpdateAsync(RefreshToken refreshToken);
}
using System.Security.Cryptography;
using System.Text;
using BasicAPI.Dtos.Auth;
using BasicAPI.Exceptions;
using BasicAPI.Models;
using BasicAPI.Repositories;
using Microsoft.AspNetCore.Identity;

namespace BasicAPI.Services;

public class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly JwtTokenService _jwtTokenService;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        JwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<UserResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim();
        var username = dto.Username.Trim();
        var fullName = dto.FullName.Trim();

        if (await _userRepository.ExistsByEmailAsync(email))
        {
            throw new ConflictException("Email đã tồn tại.");
        }

        if (await _userRepository.ExistsByUsernameAsync(username))
        {
            throw new ConflictException("Username đã tồn tại.");
        }

        var user = new User
        {
            Email = email,
            Username = username,
            FullName = fullName,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
        await _userRepository.CreateAsync(user);

        return MapUser(user);
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        var user = await _userRepository.GetByUsernameAsync(dto.Username);

        if (user is null)
        {
            return null;
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return await CreateAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto?> RefreshTokenAsync(RefreshRequestDto dto)
    {
        var oldRefreshTokenHash = HashRefreshToken(dto.RefreshToken);
        var storedRefreshToken = await _refreshTokenRepository.GetByTokenHashAsync(oldRefreshTokenHash);

        if (storedRefreshToken is null)
        {
            return null;
        }

        if (storedRefreshToken.IsRevoked || storedRefreshToken.IsExpired)
        {
            return null;
        }

        var user = storedRefreshToken.User;
        var (newRefreshToken, newRefreshTokenExpiresAt) = _jwtTokenService.GenerateRefreshToken();
        var newRefreshTokenHash = HashRefreshToken(newRefreshToken);

        storedRefreshToken.RevokedAt = DateTime.UtcNow;
        storedRefreshToken.ReplacedByTokenHash = newRefreshTokenHash;
        await _refreshTokenRepository.UpdateAsync(storedRefreshToken);

        await _refreshTokenRepository.CreateAsync(new RefreshToken
        {
            TokenHash = newRefreshTokenHash,
            ExpiresAt = newRefreshTokenExpiresAt,
            UserId = user.Id
        });

        var (accessToken, expiresAt) = _jwtTokenService.GenerateToken(user);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            RefreshToken = newRefreshToken,
            RefreshTokenExpiresAt = newRefreshTokenExpiresAt,
            User = MapUser(user)
        };
    }

    public async Task<bool> LogoutAsync(RefreshRequestDto dto)
    {
        var refreshTokenHash = HashRefreshToken(dto.RefreshToken);
        var storedRefreshToken = await _refreshTokenRepository.GetByTokenHashAsync(refreshTokenHash);

        if (storedRefreshToken is null || !storedRefreshToken.IsActive)
        {
            return false;
        }

        storedRefreshToken.RevokedAt = DateTime.UtcNow;
        await _refreshTokenRepository.UpdateAsync(storedRefreshToken);

        return true;
    }

    private async Task<AuthResponseDto> CreateAuthResponseAsync(User user)
    {
        var (accessToken, expiresAt) = _jwtTokenService.GenerateToken(user);
        var (refreshToken, refreshTokenExpiresAt) = _jwtTokenService.GenerateRefreshToken();

        await _refreshTokenRepository.CreateAsync(new RefreshToken
        {
            TokenHash = HashRefreshToken(refreshToken),
            ExpiresAt = refreshTokenExpiresAt,
            UserId = user.Id
        });

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            User = MapUser(user)
        };
    }

    private static string HashRefreshToken(string refreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToBase64String(bytes);
    }

    private static UserResponseDto MapUser(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            Username = user.Username,
            FullName = user.FullName,
            Role = user.Role
        };
    }
}
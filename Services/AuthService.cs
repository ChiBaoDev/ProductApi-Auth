using BasicAPI.Dtos.Auth;
using BasicAPI.Exceptions;
using BasicAPI.Models;
using BasicAPI.Repositories;
using Microsoft.AspNetCore.Identity;

namespace BasicAPI.Services;

public class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly JwtTokenService _jwtTokenService;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(IUserRepository userRepository, JwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<UserResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _userRepository.ExistsByEmailAsync(dto.Email))
        {
            throw new BadRequestException("Email đã tồn tại.");
        }

        if (await _userRepository.ExistsByUsernameAsync(dto.Username))
        {
            throw new BadRequestException("Username đã tồn tại.");
        }

        var user = new User
        {
            Email = dto.Email,
            Username = dto.Username,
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

        var (accessToken, expiresAt) = _jwtTokenService.GenerateToken(user);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            User = MapUser(user)
        };
    }

    private static UserResponseDto MapUser(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role
        };
    }
}
using System.Security.Claims;
using BasicAPI.Common;
using BasicAPI.Dtos.Auth;
using BasicAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BasicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _service;

    public AuthController(AuthService service)
    {
        _service = service;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _service.RegisterAsync(dto);

        return Ok(new ApiResponse<UserResponseDto>
        {
            Success = true,
            Message = "Đăng ký tài khoản thành công",
            Data = result
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await _service.LoginAsync(dto);

        if (result == null)
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = "Tên đăng nhập hoặc mật khẩu không chính xác",
                Data = null
            });
        }

        return Ok(new ApiResponse<AuthResponseDto>
        {
            Success = true,
            Message = "Đăng nhập thành công",
            Data = result
        });
    }
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequestDto dto)
    {
        var result = await _service.RefreshTokenAsync(dto);

        if (result == null)
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = "Refresh token không hợp lệ hoặc đã hết hạn",
                Data = null
            });
        }

        return Ok(new ApiResponse<AuthResponseDto>
        {
            Success = true,
            Message = "Làm mới token thành công",
            Data = result
        });
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequestDto dto)
    {
        var revoked = await _service.LogoutAsync(dto);

        if (!revoked)
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = "Refresh token không hợp lệ, đã hết hạn hoặc đã bị thu hồi",
                Data = null
            });
        }

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "Đăng xuất thành công, refresh token đã bị thu hồi",
            Data = null
        });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(idValue, out var userId))
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Message = "Token không chứa thông tin người dùng hợp lệ",
                Data = null
            });
        }

        var user = new UserResponseDto
        {
            Id = userId,
            Username = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            FullName = User.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
            Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            Role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty
        };

        return Ok(new ApiResponse<UserResponseDto>
        {
            Success = true,
            Message = "Lấy thông tin người dùng thành công",
            Data = user
        });
    }
}
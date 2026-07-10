using BasicAPI.Common;
using BasicAPI.Dtos.Auth;
using BasicAPI.Services;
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

        return Ok(new ApiResponse<AuthResponseDto>
        {
            Success = true,
            Message = "User registered successfully",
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
            Message = "User logged in successfully",
            Data = result
        });
    }
}
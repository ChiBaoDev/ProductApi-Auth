using BasicAPI.Common;
using BasicAPI.Dtos.Auth;
using BasicAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BasicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public UsersController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _userRepository.GetAllAsync();
        var result = users.Select(user => new UserResponseDto
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        }).ToList();

        return Ok(new ApiResponse<List<UserResponseDto>>
        {
            Success = true,
            Message = "Lấy danh sách người dùng thành công",
            Data = result
        });
    }
}

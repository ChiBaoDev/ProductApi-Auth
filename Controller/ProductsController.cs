using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BasicAPI.Dtos;
using BasicAPI.Services;
using BasicAPI.Common;
namespace BasicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _service;

    public ProductsController(ProductService service)
    {
        _service = service;
    }
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);

            return Ok(new ApiResponse<ProductResponseDto>()
        {
            Success = true,
            Message = "Get products successfully",
            Data = result
        });
    }
    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    public async Task<IActionResult> Create(ProductCreateDto dto)
    {
            var result = await _service.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                new ApiResponse<ProductResponseDto>()
                {
                    Success = true,
                    Message = "Product created successfully",
                    Data = result
                });
    }
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProductQueryDto query)
    {
        var result = await _service.GetAllAsync(query);

        return Ok(new ApiResponse<PagedResult<ProductResponseDto>>()
        {
            Success = true,
            Message = "Get products successfully",
            Data = result
        });
    }
    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ProductUpdateDto dto)
    {
       
            var result = await _service.UpdateAsync(id, dto);

            if (result == null)
                return NotFound();

            return Ok(new ApiResponse<ProductResponseDto>()
            {
                Success = true,
                Message = "Get products successfully",
                Data = result
            });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _service.DeleteAsync(id);

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "Product deleted successfully",
            Data = null
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id}/restore")]
    public async Task<IActionResult> Restore(int id)
    {
        var result = await _service.RestoreAsync(id);

        return Ok(new ApiResponse<ProductResponseDto>
        {
            Success = true,
            Message = "Product restored successfully",
            Data = result
        });
    }
}

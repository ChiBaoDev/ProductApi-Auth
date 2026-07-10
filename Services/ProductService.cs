using BasicAPI.Dtos;
using BasicAPI.Models;
using BasicAPI.Repositories;
using BasicAPI.Exceptions;
using BasicAPI.Common;
namespace BasicAPI.Services;

public class ProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

   public async Task<PagedResult<ProductResponseDto>> GetAllAsync(ProductQueryDto query)
    {
        query.Page = Math.Max(query.Page, 1);
        query.PageSize = Math.Min(Math.Max(query.PageSize, 1), 100);

        var result = await _repository.GetAllAsync(query);

        return new PagedResult<ProductResponseDto>
        {
            Items = result.Items.Select(MapToResponseDto).ToList(),
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }
    public async Task<ProductResponseDto> GetByIdAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product == null)
            throw new NotFoundException("Product not found");

        return MapToResponseDto(product);
    }

    public async Task<ProductResponseDto> CreateAsync(ProductCreateDto dto)
    {
        var productName = dto.Name.Trim();

        if (!await _repository.CategoryExistsAsync(dto.CategoryId))
            throw new ArgumentException("Danh mục không tồn tại.");

        if (await _repository.ExistsByNameAndCategoryAsync(productName, dto.CategoryId))
            throw new ArgumentException("Sản phẩm đã tồn tại trong danh mục này.");

        var now = DateTime.UtcNow;
        var product = new Product
        {
            Name = productName,
            Price = dto.Price,
            CategoryId = dto.CategoryId,
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false
        };

        await _repository.CreateAsync(product);

        product = await _repository.GetByIdAsync(product.Id) ?? product;

        return MapToResponseDto(product);
    }

    public async Task<ProductResponseDto> UpdateAsync(int id, ProductUpdateDto dto)
    {
        var product = await _repository.GetByIdAsync(id);

       if (product == null)
        throw new NotFoundException("Product not found");

        var productName = dto.Name.Trim();

        if (!await _repository.CategoryExistsAsync(dto.CategoryId))
            throw new ArgumentException("Danh mục không tồn tại.");

        if (await _repository.ExistsByNameAndCategoryExceptIdAsync(productName, dto.CategoryId, id))
            throw new ArgumentException("Sản phẩm đã tồn tại trong danh mục này.");

        product.Name = productName;
        product.Price = dto.Price;
        product.CategoryId = dto.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(product);

        product = await _repository.GetByIdAsync(product.Id) ?? product;

        return MapToResponseDto(product);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product == null)
        throw new NotFoundException("Product not found");

        await _repository.DeleteAsync(product);

        return true;
    }

    public async Task<ProductResponseDto> RestoreAsync(int id)
    {
        var product = await _repository.GetDeletedByIdAsync(id);

        if (product == null)
            throw new NotFoundException("Deleted product not found");

        if (!await _repository.CategoryExistsAsync(product.CategoryId))
            throw new ArgumentException("Danh mục của sản phẩm không tồn tại hoặc đã bị xóa.");

        if (await _repository.ExistsByNameAndCategoryExceptIdAsync(product.Name, product.CategoryId, id))
            throw new ArgumentException("Không thể khôi phục vì đã có sản phẩm cùng tên trong danh mục này.");

        await _repository.RestoreAsync(product);

        product = await _repository.GetByIdAsync(product.Id) ?? product;

        return MapToResponseDto(product);
    }

    private static ProductResponseDto MapToResponseDto(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty
        };
    }
}
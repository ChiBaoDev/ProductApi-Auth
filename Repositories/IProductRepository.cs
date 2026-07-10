using BasicAPI.Models;
using BasicAPI.Dtos;
namespace BasicAPI.Repositories;

public interface IProductRepository
{
    Task<PagedResult<Product>> GetAllAsync(ProductQueryDto query);

    Task<Product?> GetByIdAsync(int id);

    Task<Product?> GetDeletedByIdAsync(int id);

    Task<Product> CreateAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Product product);

    Task RestoreAsync(Product product);

    Task<bool> ExistsAsync(int id);

    Task<bool> ExistsByNameAsync(string name);

    Task<bool> ExistsByNameAndCategoryAsync(string name, int categoryId);

    Task<bool> ExistsByNameAndCategoryExceptIdAsync(string name, int categoryId, int productId);

    Task<bool> CategoryExistsAsync(int categoryId);
}
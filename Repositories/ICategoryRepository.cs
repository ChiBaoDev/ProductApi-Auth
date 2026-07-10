using BasicAPI.Models;

namespace BasicAPI.Repositories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();

    Task<Category?> GetByIdAsync(int id);

    Task<Category> CreateAsync(Category category);

    Task UpdateAsync(Category category);

    Task DeleteAsync(Category category);

    Task<bool> ExistsByNameAsync(string name);

    Task<bool> ExistsByNameExceptIdAsync(string name, int categoryId);
}

using BasicAPI.Data;
using BasicAPI.Models;
using BasicAPI.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BasicAPI.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

   public async Task<PagedResult<Product>> GetAllAsync(ProductQueryDto query)
    {
        // Khởi tạo IQueryable
        var products = _context.Products
            .Include(x => x.Category)
            .Where(x => !x.IsDeleted)
            .AsQueryable();

        // Search
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            products = products.Where(x =>
                x.Name.Contains(query.Search));
        }

        // Filter Category
        if (query.CategoryId.HasValue)
        {
            products = products.Where(x =>
                x.CategoryId == query.CategoryId.Value);
        }

        // Sort
        switch (query.SortBy?.ToLower())
        {
            case "name":
                products = query.SortOrder.ToLower() == "desc"
                    ? products.OrderByDescending(x => x.Name)
                    : products.OrderBy(x => x.Name);
                break;

            case "price":
                products = query.SortOrder.ToLower() == "desc"
                    ? products.OrderByDescending(x => x.Price)
                    : products.OrderBy(x => x.Price);
                break;

            default:
                products = products.OrderBy(x => x.Id);
                break;
        }

        // Tổng số bản ghi sau khi search/filter
        var totalItems = await products.CountAsync();

        // Lấy dữ liệu theo trang
        var items = await products
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // Trả kết quả
        return new PagedResult<Product>
        {
            Items = items,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)query.PageSize),
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public async Task<Product?> GetDeletedByIdAsync(int id)
    {
        return await _context.Products
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        _context.Products.Add(product);

        await _context.SaveChangesAsync();

        return product;
    }

    public async Task UpdateAsync(Product product)
    {
        _context.Products.Update(product);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Product product)
    {
        product.IsDeleted = true;
        product.DeletedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;

        _context.Products.Update(product);

        await _context.SaveChangesAsync();
    }

    public async Task RestoreAsync(Product product)
    {
        product.IsDeleted = false;
        product.DeletedAt = null;
        product.UpdatedAt = DateTime.UtcNow;

        _context.Products.Update(product);

        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Products.AnyAsync(x => x.Id == id && !x.IsDeleted);
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await _context.Products.AnyAsync(x => x.Name == name && !x.IsDeleted);
    }

    public async Task<bool> ExistsByNameAndCategoryAsync(string name, int categoryId)
    {
        return await _context.Products.AnyAsync(x =>
            x.Name == name &&
            x.CategoryId == categoryId &&
            !x.IsDeleted);
    }

    public async Task<bool> ExistsByNameAndCategoryExceptIdAsync(string name, int categoryId, int productId)
    {
        return await _context.Products.AnyAsync(x =>
            x.Id != productId &&
            x.Name == name &&
            x.CategoryId == categoryId &&
            !x.IsDeleted);
    }

    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _context.Categories.AnyAsync(x => x.Id == categoryId && !x.IsDeleted);
    }
}
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Services.Interfaces;

namespace _4th_Semester_Lib.Services;

/// <summary>
/// Thin for now. This is where search, sorting and paging rules (story 7)
/// and admin rules (story 9) will be added.
/// </summary>
public class ProductService : IProductService
{
    private readonly IProductRepository _products;

    public ProductService(IProductRepository products)
    {
        _products = products;
    }

    public Task<IReadOnlyList<Product>> GetProductsAsync() =>
        _products.GetActiveAsync();

    public Task<Product?> GetProductAsync(int id) =>
        id < 1 ? Task.FromResult<Product?>(null) : _products.GetActiveByIdAsync(id);
}

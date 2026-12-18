using _4th_Semester_Lib.Model;

namespace _4th_Semester_Lib.Services.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<Product>> GetProductsAsync();
    Task<Product?> GetProductAsync(int id);
}

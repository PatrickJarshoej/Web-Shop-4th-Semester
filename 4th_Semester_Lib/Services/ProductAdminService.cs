using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Services.Interfaces;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services;

public class ProductAdminService : IProductAdminService
{
    private const int NameMaxLength = 100;            // Products.Name
    private const int DescriptionMaxLength = 1000;    // Products.Description
    private const decimal MaxPrice = 99_999_999.99m;  // DECIMAL(10,2)
    private const int MaxStock = 1_000_000;

    private readonly IProductRepository _products;
    private readonly IUserRepository _users;
    private readonly IAuditRepository _audit;

    public ProductAdminService(IProductRepository products, IUserRepository users, IAuditRepository audit)
    {
        _products = products;
        _users = users;
        _audit = audit;
    }

    // Reads rely on the page's authorization policy. Writes below re-check the role.
    public Task<IReadOnlyList<Product>> GetAllAsync() => _products.GetAllAsync();

    public Task<Product?> GetAsync(int id) =>
        id < 1 ? Task.FromResult<Product?>(null) : _products.GetByIdAsync(id);

    public async Task<ProductAdminResult> CreateAsync(int adminUserId, ProductInput input)
    {
        if (!await EnsureAdminAsync(adminUserId, "ProductCreate"))
            return ProductAdminResult.Denied();

        var errors = Validate(input);
        if (errors.Count > 0)
            return ProductAdminResult.Invalid(errors);

        var newId = await _products.CreateAsync(ToProduct(input));

        await _audit.LogAsync(adminUserId, "ProductCreated",
            $"ProductId={newId}; Stock={input.StockQuantity}");

        return ProductAdminResult.Success(newId);
    }

    public async Task<ProductAdminResult> UpdateAsync(int adminUserId, int productId, ProductInput input)
    {
        if (!await EnsureAdminAsync(adminUserId, "ProductUpdate"))
            return ProductAdminResult.Denied();

        var errors = Validate(input);
        if (errors.Count > 0)
            return ProductAdminResult.Invalid(errors);

        var product = ToProduct(input);
        product.Id = productId;

        var found = await _products.UpdateAsync(product);
        if (!found)
            return ProductAdminResult.Invalid(new[] { "The product does not exist." });

        await _audit.LogAsync(adminUserId, "ProductUpdated",
            $"ProductId={productId}; Stock={input.StockQuantity}");

        return ProductAdminResult.Success(productId);
    }

    public async Task<ProductAdminResult> SetActiveAsync(int adminUserId, int productId, bool isActive)
    {
        if (!await EnsureAdminAsync(adminUserId, "ProductSetActive"))
            return ProductAdminResult.Denied();

        var found = await _products.SetActiveAsync(productId, isActive);
        if (!found)
            return ProductAdminResult.Invalid(new[] { "The product does not exist." });

        await _audit.LogAsync(adminUserId,
            isActive ? "ProductReactivated" : "ProductDeactivated",
            $"ProductId={productId}");

        return ProductAdminResult.Success(productId);
    }

    // ---- Helpers -------------------------------------------------------

    // Looks the role up in the database on every write. A demoted admin loses
    // access immediately, even if their cookie still says "Admin".
    // attemptedAction is always one of our own constants, never user input.
    private async Task<bool> EnsureAdminAsync(int userId, string attemptedAction)
    {
        var user = await _users.GetByIdAsync(userId);

        if (user is not null && user.Role == Roles.Admin)
            return true;

        await _audit.LogAsync(userId, "AdminAccessDenied", $"Attempted={attemptedAction}");
        return false;
    }

    private static Product ToProduct(ProductInput input)
    {
        var description = input.Description?.Trim();

        return new Product
        {
            Name = input.Name.Trim(),
            Description = string.IsNullOrEmpty(description) ? null : description,
            Price = input.Price,
            StockQuantity = input.StockQuantity
        };
    }

    private static List<string> Validate(ProductInput input)
    {
        var errors = new List<string>();
        var name = (input.Name ?? string.Empty).Trim();

        if (name.Length == 0)
            errors.Add("Name is required.");
        else if (name.Length > NameMaxLength)
            errors.Add($"Name can be at most {NameMaxLength} characters.");

        if (input.Description is { } description && description.Trim().Length > DescriptionMaxLength)
            errors.Add($"Description can be at most {DescriptionMaxLength} characters.");

        if (input.Price < 0 || input.Price > MaxPrice)
            errors.Add($"Price must be between 0 and {MaxPrice:0.00}.");
        else if (decimal.Round(input.Price, 2) != input.Price)
            errors.Add("Price can have at most 2 decimals.");

        if (input.StockQuantity < 0 || input.StockQuantity > MaxStock)
            errors.Add($"Stock must be between 0 and {MaxStock}.");

        return errors;
    }
}

using System.Globalization;
using System.Text;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed record CategoryDto(int Id, string Name, bool IsActive);
public sealed record ProductDto(int Id, string Name, int CategoryId, string CategoryName, decimal Price,
    bool IsActive, bool CategoryActive)
{
    public bool CanOrder => IsActive && CategoryActive && Price > 0;
}

public interface ICategoryService
{
    int Create(string name);
    void Update(int id, string name);
    IReadOnlyList<CategoryDto> List(string? search = null);
    void SetActive(int id, bool active);
    void Delete(int id);
}

public interface IProductService
{
    int Create(int categoryId, string name, decimal price);
    void Update(int id, int categoryId, string name, decimal price);
    void SetPrice(int id, decimal price);
    IReadOnlyList<ProductDto> List(string? search = null, int? categoryId = null);
    void SetActive(int id, bool active);
    void Delete(int id);
}

internal static class Menu
{
    private static readonly CompareInfo Turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public static string ValidateName(string name, IEnumerable<string> existing)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Contains('\0'))
            throw new BusinessException("Geçerli bir ad girin.");

        string value;
        try
        {
            value = name.Trim().Normalize();
        }
        catch (ArgumentException error)
        {
            throw new BusinessException("Ad geçersiz karakter içeriyor.", error);
        }
        if (value.EnumerateRunes().Count() > 100)
            throw new BusinessException("Ad en fazla 100 karakter olabilir.");
        if (existing.Any(other => Turkish.Compare(other, value, CompareOptions.IgnoreCase) == 0))
            throw new BusinessException("Bu ad zaten kullanılıyor.");

        return value;
    }

    public static bool Matches(string name, string? search) =>
        string.IsNullOrWhiteSpace(search)
        || Turkish.IndexOf(name, search.Trim(), CompareOptions.IgnoreCase) >= 0;
}

internal sealed class CategoryService(RestaurantStore store) : ICategoryService
{
    public int Create(string name)
    {
        var category = new Category { Name = name };
        store.Write(db =>
        {
            category.Name = Menu.ValidateName(name, db.Categories.Select(row => row.Name));
            db.Categories.Add(category);
        });
        return category.Id;
    }

    public void Update(int id, string name) => store.Write(db =>
    {
        var category = Find(db, id);
        category.Name = Menu.ValidateName(name, db.Categories.Where(row => row.Id != id).Select(row => row.Name));
    });

    public IReadOnlyList<CategoryDto> List(string? search = null) => store.Read(db =>
        db.Categories.OrderBy(row => row.Name).Select(row => new CategoryDto(row.Id, row.Name, row.IsActive))
            .AsEnumerable().Where(row => Menu.Matches(row.Name, search)).ToList());

    public void SetActive(int id, bool active) => store.Write(db => Find(db, id).IsActive = active);

    public void Delete(int id) => store.Write(db =>
    {
        var category = Find(db, id);
        if (db.Products.Any(product => product.CategoryId == id))
            throw new BusinessException("Ürünü olan kategori silinemez. Kategoriyi pasife alabilirsiniz.");
        db.Categories.Remove(category);
    });

    internal static Category Find(RestaurantDbContext db, int id) =>
        db.Categories.Find(id) ?? throw new BusinessException("Kategori bulunamadı.");
}

internal sealed class ProductService(RestaurantStore store) : IProductService
{
    public int Create(int categoryId, string name, decimal price)
    {
        var product = new Product { Name = name };
        store.Write(db =>
        {
            Assign(db, product, categoryId, name, price);
            db.Products.Add(product);
        });
        return product.Id;
    }

    public void Update(int id, int categoryId, string name, decimal price) =>
        store.Write(db => Assign(db, Find(db, id), categoryId, name, price));

    public void SetPrice(int id, decimal price) => store.Write(db => Find(db, id).Price = ValidatePrice(price));

    public IReadOnlyList<ProductDto> List(string? search = null, int? categoryId = null) => store.Read(db =>
        db.Products.Where(row => categoryId == null || row.CategoryId == categoryId)
            .OrderBy(row => row.Name)
            .Select(row => new ProductDto(row.Id, row.Name, row.CategoryId, row.Category.Name,
                row.Price, row.IsActive, row.Category.IsActive))
            .AsEnumerable().Where(row => Menu.Matches(row.Name, search)).ToList());

    public void SetActive(int id, bool active) => store.Write(db =>
    {
        var product = Find(db, id);
        if (active)
            RequireActiveCategory(db, product.CategoryId);
        product.IsActive = active;
    });

    public void Delete(int id) => store.Write(db =>
    {
        var product = Find(db, id);
        if (db.OrderItems.Any(item => item.ProductId == id))
            throw new BusinessException("Siparişte kullanılan ürün silinemez. Ürünü pasife alabilirsiniz.");
        db.Products.Remove(product);
    });

    private static void Assign(RestaurantDbContext db, Product product, int categoryId, string name, decimal price)
    {
        RequireActiveCategory(db, categoryId);
        var siblings = db.Products.Where(row => row.CategoryId == categoryId && row.Id != product.Id);
        product.Name = Menu.ValidateName(name, siblings.Select(row => row.Name));
        product.Price = ValidatePrice(price);
        product.CategoryId = categoryId;
    }

    private static void RequireActiveCategory(RestaurantDbContext db, int categoryId)
    {
        if (!CategoryService.Find(db, categoryId).IsActive)
            throw new BusinessException("Etkin bir kategori seçin.");
    }

    private static decimal ValidatePrice(decimal price)
    {
        if (price <= 0 || price > long.MaxValue / 100m || decimal.Round(price, 2) != price)
            throw new BusinessException("Fiyat pozitif, kuruş hassasiyetinde ve geçerli aralıkta olmalıdır.");
        return price;
    }

    private static Product Find(RestaurantDbContext db, int id) =>
        db.Products.Find(id) ?? throw new BusinessException("Ürün bulunamadı.");
}

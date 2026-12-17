using ApiEcommerce.Models;

namespace ApiEcommerce.Repository.Interfaces;

public interface IProductRepository
{
    ICollection<Product> GetProducts();
    ICollection<Product> GetProductsForCategory(int categoryId);
    ICollection<Product> SearchProduct(string nameOrDescription);
    Product? GetProduct(int id);
    bool BuyProduct(string name, int quantity);
    bool ProductExists(int id);
    bool ProductExists(string name);

    // CRUD methods
    bool CreateProduct(Product product);
    bool UpdateProduct(Product product);
    bool DeleteProduct(Product product);

    bool Save();
}

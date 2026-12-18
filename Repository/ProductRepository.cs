using ApiEcommerce.Data;
using ApiEcommerce.Models;
using ApiEcommerce.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ApiEcommerce.Repository;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ProductRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public bool BuyProduct(string name, int quantity)
    {
        if (string.IsNullOrEmpty(name) || quantity <= 0)
        {
            return false;
        }

        var product = _applicationDbContext.Products.FirstOrDefault(pr => pr.Name.ToLower().Trim() == name.ToLower().Trim());
        if (product == null || product.Stock < quantity)
        {
            return false;
        }

        product.Stock -= quantity;

        _applicationDbContext.Products.Update(product);
        return Save();
    }

    public Product? GetProduct(int id)
    {
        if (id <= 0)
        {
            return null;
        }
        return _applicationDbContext.Products.Include(pr => pr.Category).FirstOrDefault(pr => pr.Id == id);
    }

    public ICollection<Product> GetProducts()
    {
        return _applicationDbContext.Products.Include(pr => pr.Category).OrderBy(pr => pr.Name).ToList();
    }

    public ICollection<Product> GetProductsForCategory(int categoryId)
    {
        if (categoryId <= 0)
        {
            return new List<Product>();
        }

        return _applicationDbContext.Products.Include(pr => pr.Category).Where(pr => pr.CategoryId == categoryId).OrderBy(pr => pr.Name).ToList();
    }

    public bool ProductExists(int id)
    {
        if (id <= 0)
        {
            return false;
        }

        return _applicationDbContext.Products.Any(pr => pr.Id == id);
    }

    public bool ProductExists(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        return _applicationDbContext.Products.Any(pr => pr.Name.ToLower().Trim() == name.ToLower().Trim());
    }

    public ICollection<Product> SearchProduct(string nameOrDescription)
    {
        IQueryable<Product> query = _applicationDbContext.Products;

        var searchByNameOrDescription = nameOrDescription.ToLower().Trim();
        if (!string.IsNullOrWhiteSpace(searchByNameOrDescription))
        {
            query = query.Include(pr => pr.Category).Where(pr => pr.Name.ToLower().Trim().Contains(searchByNameOrDescription) ||
            pr.Description.ToLower().Trim().Contains(searchByNameOrDescription));
        }

        return query.OrderBy(pr => pr.Name).ThenBy(pr => pr.Description).ToList();
    }

    public bool CreateProduct(Product product)
    {
        if (product == null)
        {
            return false;
        }

        product.CreatedAt = DateTime.Now;
        
        _applicationDbContext.Products.Add(product);
        return Save();
    }

    public bool UpdateProduct(Product product)
    {
        if (product == null)
        {
            return false;
        }

        product.UpdatedAt = DateTime.Now;

        _applicationDbContext.Products.Update(product);
        return Save();
    }

    public bool DeleteProduct(Product product)
    {
        if (product == null)
        {
            return false;
        }

        _applicationDbContext.Products.Remove(product);
        return Save();
    }

    public bool Save()
    {
        return _applicationDbContext.SaveChanges() >= 0;
    }

    #region Products in pages
    public ICollection<Product> GetProductsInPages(int pageNumber, int pageSize)
    {
        return _applicationDbContext.Products
            .Include(pr => pr.Category)
            .OrderBy(pr => pr.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    public int GetTotalProducts()
    {
        return _applicationDbContext.Products.Count();
    }
    #endregion
}

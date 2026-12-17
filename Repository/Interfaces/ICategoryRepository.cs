using ApiEcommerce.Models;

namespace ApiEcommerce.Repository.Interfaces;

public interface ICategoryRepository
{
    ICollection<Category> GetCategories();
    Category? GetCategory(int id);
    bool CategoryExists(int id);
    bool CategoryExists(string name);

    // CRUD methods
    bool CreateCategory(Category category);
    bool UpdateCategory(Category category);
    bool DeleteCategory(Category category);

    bool Save();
}

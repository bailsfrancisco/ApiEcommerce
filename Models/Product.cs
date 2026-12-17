using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ApiEcommerce.Models;

public class Product
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    
    [Range(0, double.MaxValue)] // Permite ingresar valores decimales de 0 hasta el máximo valor de los decimales, no permite negativos.
    [Precision(30, 6)]
    public decimal Price { get; set; }
    
    public string ImageUrl { get; set; } = string.Empty;
    public string? ImageUrlLocal { get; set; }

    [Required]
    public string SKU { get; set; } = string.Empty; // PROD-001-BLK-M
    
    [Range(0, int.MaxValue)] // Permite ingresar enteros desde 0 hasta el máximo valor de enteros, no permite negativos.
    public int Stock { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    public DateTime? UpdatedAt { get; set; } = null;    

    public int CategoryId { get; set; }

    [ForeignKey("CategoryId")]
    public required Category Category { get; set; }
}

using EShopService.Models;
using Microsoft.AspNetCore.Mvc;

namespace EShopService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    // Kontrolery są tworzone na każde żądanie, więc kolekcja musi być statyczna,
    // aby dane przetrwały między wywołaniami (magazyn w pamięci operacyjnej).
    private static readonly object _lock = new();
    private static int _nextId = 3;

    private static readonly List<Product> _products = new()
    {
        new Product
        {
            Id = 1, Name = "Mysz bezprzewodowa", Ean = "5901234123457", Price = 89.99m,
            Stock = 25, Sku = "MOUSE-001",
            Category = new Category { Id = 1, Name = "Akcesoria", CreatedAt = DateTime.UtcNow, CreatedBy = Guid.Empty },
            CreatedAt = DateTime.UtcNow, CreatedBy = Guid.Empty
        },
        new Product
        {
            Id = 2, Name = "Klawiatura mechaniczna", Ean = "5901234123464", Price = 299.00m,
            Stock = 10, Sku = "KEYB-002",
            Category = new Category { Id = 1, Name = "Akcesoria", CreatedAt = DateTime.UtcNow, CreatedBy = Guid.Empty },
            CreatedAt = DateTime.UtcNow, CreatedBy = Guid.Empty
        }
    };

    // GET api/product
    [HttpGet]
    public ActionResult<IEnumerable<Product>> GetAll()
    {
        lock (_lock)
        {
            return Ok(_products.Where(p => !p.Deleted).ToList());
        }
    }

    // GET api/product/1
    [HttpGet("{id:int}")]
    public ActionResult<Product> GetById(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
            return product is null ? NotFound() : Ok(product);
        }
    }

    // POST api/product
    [HttpPost]
    public ActionResult<Product> Create([FromBody] Product product)
    {
        lock (_lock)
        {
            product.Id = _nextId++;
            product.Deleted = false;
            product.CreatedAt = DateTime.UtcNow;
            product.CreatedBy = Guid.Empty;      // docelowo: id zalogowanego użytkownika
            product.UpdatedAt = null;
            product.UpdatedBy = null;

            _products.Add(product);
            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }
    }

    // PUT api/product/1
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Product updated)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
            if (product is null) return NotFound();

            product.Name = updated.Name;
            product.Ean = updated.Ean;
            product.Price = updated.Price;
            product.Stock = updated.Stock;
            product.Sku = updated.Sku;
            product.Category = updated.Category;
            product.UpdatedAt = DateTime.UtcNow;
            product.UpdatedBy = Guid.Empty;      // docelowo: id zalogowanego użytkownika

            return NoContent();
        }
    }

    // DELETE api/product/1  (usunięcie logiczne)
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
            if (product is null) return NotFound();

            product.Deleted = true;
            product.UpdatedAt = DateTime.UtcNow;
            product.UpdatedBy = Guid.Empty;

            return NoContent();
        }
    }
}

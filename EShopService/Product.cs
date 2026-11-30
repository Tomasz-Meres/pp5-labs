using System.ComponentModel.DataAnnotations.Schema;

namespace EShopService.Models;

public class Product : BaseModel
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Europejski kod kreskowy (EAN).</summary>
    public string Ean { get; set; } = string.Empty;

    /// <summary>Cena jednostkowa, precyzja decimal(10,2).</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    /// <summary>Liczba sztuk w magazynie (domyślnie 0).</summary>
    public int Stock { get; set; } = 0;

    /// <summary>Kod magazynowy SKU.</summary>
    public string Sku { get; set; } = string.Empty;

    public Category? Category { get; set; }
}

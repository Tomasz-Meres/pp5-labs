namespace EShopService.Models;

/// <summary>
/// Abstrakcyjna klasa bazowa: pola identyfikacji i audytu wspólne dla wszystkich modeli.
/// </summary>
public abstract class BaseModel
{
    public int Id { get; set; }

    /// <summary>Flaga logicznego usunięcia (dezaktywacji) rekordu.</summary>
    public bool Deleted { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }

    /// <summary>Pole opcjonalne – null, dopóki rekord nie został zmodyfikowany.</summary>
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

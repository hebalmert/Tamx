namespace Tamx.Domain.EntitiesInvenDTO;

//Resumen de un producto para el periodo filtrado
public class InventorySummaryDTO
{
    public string? ProductName { get; set; }

    public decimal CurrentStock { get; set; }

    public decimal Entries { get; set; }

    public decimal Exits { get; set; }
}

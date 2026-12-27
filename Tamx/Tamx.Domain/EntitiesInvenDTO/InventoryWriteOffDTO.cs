namespace Tamx.Domain.EntitiesInvenDTO;

// Solicitud de baja (salida por ajuste) de un producto de una bodega.
public class InventoryWriteOffDTO
{
    public Guid ProductId { get; set; }
    public Guid ProductStorageId { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
    public string? ResponsibleName { get; set; }
}

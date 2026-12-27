namespace Tamx.Domain.EntitiesInvenDTO;

// Solicitud de traslado de un producto entre dos bodegas de la misma corporacion.
public class InventoryTransferDTO
{
    public Guid ProductId { get; set; }
    public Guid FromProductStorageId { get; set; }
    public Guid ToProductStorageId { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
    public string? ResponsibleName { get; set; }
}

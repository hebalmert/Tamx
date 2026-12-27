namespace Tamx.Domain.EntitiesInvenDTO;

//Un traslado o un descargue: un solo registro por documento
public class InventoryDocumentDTO
{
    public Guid InventoryMovementId { get; set; }

    public bool IsTransfer { get; set; }

    public int DocumentNumber { get; set; }

    public DateTime DateCreated { get; set; }

    public string? ProductName { get; set; }

    public string? CategoryName { get; set; }

    //Bodega de donde sale la mercancia
    public string? StorageName { get; set; }

    //Solo traslados
    public string? ToStorageName { get; set; }

    public decimal Quantity { get; set; }

    public string? ResponsibleName { get; set; }

    public string? UserByName { get; set; }

    public string? Reason { get; set; }

    //TR = traslado, BJ = descargue
    public string Document => $"{(IsTransfer ? "TR" : "BJ")}-{DocumentNumber:0000}";
}

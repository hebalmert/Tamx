using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesInvenDTO;

//Fila de movimientos: solo lo que pinta la pantalla
public class InventoryMovementDTO
{
    public DateTime DateCreated { get; set; }

    public InventoryMovementType MovementType { get; set; }

    public string? ProductName { get; set; }

    public string? StorageName { get; set; }

    public decimal StockBefore { get; set; }

    public decimal StockAfter { get; set; }

    public string? UserByName { get; set; }

    public string? Reason { get; set; }

    public Guid InventoryMovementId { get; set; }

    public int? DocumentNumber { get; set; }

    public string? ResponsibleName { get; set; }

    //TR = traslado, BJ = baja
    public string? Document => DocumentNumber is { } number
        ? $"{(MovementType == InventoryMovementType.ManualAdjustment ? "BJ" : "TR")}-{number:0000}"
        : null;
}

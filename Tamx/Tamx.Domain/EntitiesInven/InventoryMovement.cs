using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesInven;

public class InventoryMovement
{
    public Guid InventoryMovementId { get; set; }
    public InventoryMovementType MovementType { get; set; }
    public Guid ProductId { get; set; }
    public Guid ProductStorageId { get; set; }
    public Guid? WorkOrderId { get; set; }
    public Guid? WorkOrderDetailId { get; set; }
    public Guid? WorkOrderDetailPartId { get; set; }

    public decimal Quantity { get; set; }
    public decimal StockBefore { get; set; }
    public decimal StockAfter { get; set; }

    [Required, MaxLength(250)]
    public string Reason { get; set; } = null!;

    public DateTime DateCreated { get; set; }

    //Solo traslados y bajas: numero del comprobante y quien responde por la mercancia
    public int? DocumentNumber { get; set; }

    [MaxLength(100)]
    public string? ResponsibleName { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? UserByName { get; set; }

    public int CorporationId { get; set; }

    public Product? Product { get; set; }
    public ProductStorage? ProductStorage { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public WorkOrderDetail? WorkOrderDetail { get; set; }
    public WorkOrderDetailPart? WorkOrderDetailPart { get; set; }
    public Corporation? Corporation { get; set; }
}

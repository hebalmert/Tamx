using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;

namespace Tamx.Domain.EntitiesDent;

/// <summary>
/// Repuesto utilizado por un servicio dentro de una orden de trabajo.
/// Los valores comerciales se conservan como una foto para que los cambios
/// posteriores en el catálogo no alteren la orden ni la cuenta por cobrar.
/// </summary>
public class WorkOrderDetailPart
{
    public Guid WorkOrderDetailPartId { get; set; }
    public Guid WorkOrderDetailId { get; set; }
    public Guid ProductId { get; set; }
    public Guid ProductStorageId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public WorkOrderDetail? WorkOrderDetail { get; set; }
    public Product? Product { get; set; }
    public ProductStorage? ProductStorage { get; set; }
}

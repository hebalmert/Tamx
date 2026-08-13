using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesPersonas;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrderDetail
{
    public Guid WorkOrderDetailId { get; set; }
    public Guid WorkOrderId { get; set; }
    public Guid ServiceClientId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductStorageId { get; set; }
    public Guid? TechnicianId { get; set; }
    public WorkOrderDetailStatus Status { get; set; } = WorkOrderDetailStatus.Pending;
    public decimal Quantity { get; set; } = 1;
    public decimal ProductQuantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal ProductUnitPrice { get; set; }
    public decimal ProductTaxRate { get; set; }

    [MaxLength(1000)]
    public string? Instructions { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public WorkOrder? WorkOrder { get; set; }
    public ServiceClient? ServiceClient { get; set; }
    public Product? Product { get; set; }
    public ProductStorage? ProductStorage { get; set; }
    public Technician? Technician { get; set; }
    public ICollection<WorkOrderDetailHistory>? History { get; set; }
    public ICollection<WorkOrderDetailPart>? Parts { get; set; }
}

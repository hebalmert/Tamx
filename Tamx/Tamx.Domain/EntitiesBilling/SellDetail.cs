using System.ComponentModel.DataAnnotations;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesBilling;

public class SellDetail
{
    public Guid SellDetailId { get; set; }
    public Guid SellId { get; set; }
    //Vacio en las lineas de producto
    public Guid? WorkOrderDetailId { get; set; }
    public Guid? WorkOrderDetailPartId { get; set; }
    public SellDetailType DetailType { get; set; }

    [MaxLength(50)]
    public string? ServiceCode { get; set; }

    [MaxLength(250)]
    public string ServiceName { get; set; } = null!;

    [MaxLength(250)]
    public string? ProductName { get; set; }

    [MaxLength(1000)]
    public string? Instructions { get; set; }

    public decimal Quantity { get; set; }
    public Guid? TaxId { get; set; }
    public decimal TaxRate { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitTaxAmount { get; set; }
    public decimal UnitTotal { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TotalTax { get; set; }
    public decimal Total { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public Sell? Sell { get; set; }
    public WorkOrderDetail? WorkOrderDetail { get; set; }
    public WorkOrderDetailPart? WorkOrderDetailPart { get; set; }
}

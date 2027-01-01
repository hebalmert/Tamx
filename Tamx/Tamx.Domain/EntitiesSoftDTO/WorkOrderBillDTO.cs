using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.Domain.EntitiesSoftDTO;

//La cuenta de la orden: servicios y productos, cada uno una linea
public class WorkOrderBillDTO
{
    public string? WorkshopName { get; set; }
    public List<BillServiceDTO> Services { get; set; } = [];
    public List<BillPartDTO> Parts { get; set; } = [];
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

public class BillServiceDTO
{
    public Guid WorkOrderDetailId { get; set; }
    public string Name { get; set; } = null!;
    public string Technician { get; set; } = string.Empty;
    public WorkOrderDetailStatus Status { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public int Photos { get; set; }
}

public class BillPartDTO
{
    //null = producto que viene dentro del servicio; se cambia editando el servicio
    public Guid? WorkOrderDetailPartId { get; set; }
    public string Name { get; set; } = null!;
    public string StorageName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

//Lo que se puede cargar de un repuesto en el taller de la orden
public class PartAvailabilityDTO
{
    public List<PartStorageDTO> Storages { get; set; } = [];
    public List<IntItemModel> Prices { get; set; } = [];
    //Precio con impuesto de cada nivel, en el mismo orden de Prices
    public List<decimal> UnitTotals { get; set; } = [];
    public string? Warning { get; set; }
}

public class PartStorageDTO
{
    public Guid Value { get; set; }
    public string Name { get; set; } = null!;
    public decimal Stock { get; set; }
}

//Lo que se puede cambiar de un producto ya cargado
public class PartEditDTO
{
    public Guid WorkOrderDetailPartId { get; set; }
    public Guid ProductId { get; set; }
    public string Name { get; set; } = null!;
    public Guid ProductStorageId { get; set; }
    public decimal Quantity { get; set; }
    public int PriceLevel { get; set; }
    public List<PartStorageDTO> Storages { get; set; } = [];
    public List<IntItemModel> Prices { get; set; } = [];
}

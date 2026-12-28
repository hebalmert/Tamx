using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesSoftDTO;

public class VehicleHistoryDTO
{
    public Guid VehicleId { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int? Year { get; set; }
    public string? Color { get; set; }
    public string? Vin { get; set; }
    public string OwnerName { get; set; } = string.Empty;

    //Totales de toda la historia, no solo de la pagina
    public int VisitCount { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastVisit { get; set; }
    public int? LastMileage { get; set; }

    public List<VehicleVisitDTO> Visits { get; set; } = [];
}

public class VehicleVisitDTO
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string? Plate { get; set; }
    public int? Mileage { get; set; }
    public decimal Total { get; set; }
    public Guid? SellId { get; set; }
    public int EntryPhotos { get; set; }
    public List<VehicleVisitServiceDTO> Services { get; set; } = [];
    public List<VehicleVisitPartDTO> Parts { get; set; } = [];
}

public class VehicleVisitServiceDTO
{
    public Guid WorkOrderDetailId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TechnicianName { get; set; }
    public int Photos { get; set; }
}

public class VehicleVisitPartDTO
{
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}

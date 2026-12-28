namespace Tamx.Domain.EntitiesSoftDTO;

public class JobHistoryDTO
{
    public Guid WorkOrderDetailId { get; set; }
    public int WorkOrderNumber { get; set; }
    public string? Plate { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public DateTime? CompletedDate { get; set; }
}

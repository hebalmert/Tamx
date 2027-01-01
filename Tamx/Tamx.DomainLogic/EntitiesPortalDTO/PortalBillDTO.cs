namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalBillDTO
{
    public Guid CxCBillId { get; set; }
    public DateTime DateCreated { get; set; }
    public string? CollectionNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Plate { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? VehicleName { get; set; }
    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public bool Cancelled { get; set; }
    public List<PortalBillPaymentDTO> CxCBillDetails { get; set; } = new();
}

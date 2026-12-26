namespace Tamx.DomainLogic.EntitiesSoftDTO;

public class WorkOrderAcceptanceSignatureDTO
{
    public Guid WorkOrderId { get; set; }
    public string SignatureBase64 { get; set; } = string.Empty;
}

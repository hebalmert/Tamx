using Tamx.DomainLogic.EnumTypes;

namespace Tamx.DomainLogic.EntitiesPortalDTO;

public class PortalImageDTO
{
    public Guid WorkOrderDetailImageId { get; set; }
    public WorkOrderImageType ImageType { get; set; }
    public string? ImageFullPath { get; set; }
}

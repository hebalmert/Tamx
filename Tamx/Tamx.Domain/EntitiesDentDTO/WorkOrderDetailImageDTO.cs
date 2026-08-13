using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesDentDTO;

public class WorkOrderDetailImageDTO
{
    public Guid WorkOrderDetailId { get; set; }

    public WorkOrderImageType ImageType { get; set; }

    public string ImgBase64 { get; set; } = null!;
}

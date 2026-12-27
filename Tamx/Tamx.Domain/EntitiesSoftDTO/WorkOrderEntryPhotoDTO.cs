using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesSoftDTO;

public class WorkOrderEntryPhotoDTO
{
    //Vacio mientras la foto no se ha guardado
    public Guid Id { get; set; }
    public Guid WorkOrderId { get; set; }
    public EntryPhotoView View { get; set; }
    public string? ImgBase64 { get; set; }
    public string? Url { get; set; }
    public DateTime? DateCreated { get; set; }
}

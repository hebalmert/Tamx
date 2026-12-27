using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSoft;

public class WorkOrderEntryPhoto
{
    public Guid WorkOrderEntryPhotoId { get; set; }

    public Guid WorkOrderId { get; set; }

    public EntryPhotoView View { get; set; }

    [Required]
    [MaxLength(150)]
    public string Imagen { get; set; } = null!;

    public DateTime DateCreated { get; set; }

    [MaxLength(150)]
    public string? RegisterByName { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public WorkOrder? WorkOrder { get; set; }
}

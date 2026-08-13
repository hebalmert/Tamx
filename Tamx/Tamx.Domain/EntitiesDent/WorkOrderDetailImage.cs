using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesDent;

public class WorkOrderDetailImage
{
    public Guid WorkOrderDetailImageId { get; set; }

    public Guid WorkOrderDetailId { get; set; }

    public WorkOrderImageType ImageType { get; set; }

    [Required]
    [MaxLength(150)]
    public string Imagen { get; set; } = null!;

    public DateTime DateCreated { get; set; }

    [MaxLength(150)]
    public string? RegisterByName { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public WorkOrderDetail? WorkOrderDetail { get; set; }

    [NotMapped] public string? ImageFullPath { get; set; }

    [NotMapped] public string? ImgBase64 { get; set; }
}

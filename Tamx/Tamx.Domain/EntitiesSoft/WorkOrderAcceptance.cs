using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesSoft;

public class WorkOrderAcceptance
{
    public Guid WorkOrderAcceptanceId { get; set; }
    public Guid WorkOrderId { get; set; }

    [Required, MaxLength(260)]
    public string FileName { get; set; } = null!;

    public DateTime GeneratedDate { get; set; } = DateTime.UtcNow;
    public DateTime? SignedDate { get; set; }

    [MaxLength(450)]
    public string? SignedByUserId { get; set; }

    [MaxLength(150)]
    public string? SignedByName { get; set; }

    public int CorporationId { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public Corporation? Corporation { get; set; }

    public bool IsSigned => SignedDate.HasValue;
}

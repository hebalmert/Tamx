using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesPayment;

public class CxCBillCancelDTO
{
    public Guid CxCBillId { get; set; }

    [Required, MaxLength(500)]
    public string Reason { get; set; } = null!;
}

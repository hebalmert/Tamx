using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPayroll;

public class PayrollPeriod
{
    public Guid PayrollPeriodId { get; set; }
    public DateTime DateCreated { get; set; }

    [Required, MaxLength(80)]
    public string PeriodName { get; set; } = null!;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    //0 = nominas anteriores, sin forma de pago
    public PaymentMethod PaymentMethod { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public ICollection<PayrollDetail>? Details { get; set; }
}

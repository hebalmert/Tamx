using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPayroll;

public class PayrollDetail
{
    public Guid PayrollDetailId { get; set; }
    public Guid PayrollPeriodId { get; set; }
    public Guid EmployeeId { get; set; }

    [Required, MaxLength(120)]
    public string EmployeeName { get; set; } = null!;

    [MaxLength(50)]
    public string? Position { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    //Cuando el servidor de correo recibio el ticket (UTC)
    public DateTime? TicketSentDate { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }

    public PayrollPeriod? PayrollPeriod { get; set; }

    public Employee? Employee { get; set; }
}

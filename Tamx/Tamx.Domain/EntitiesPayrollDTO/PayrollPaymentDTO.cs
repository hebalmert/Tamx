namespace Tamx.Domain.EntitiesPayrollDTO;

public class PayrollPaymentDTO
{
    public Guid PayrollDetailId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Email { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    //Cuando se genero el pago (UTC)
    public DateTime PaidDate { get; set; }
    public decimal Amount { get; set; }
    public DateTime? TicketSentDate { get; set; }
}

public class PayrollPaymentSummaryDTO
{
    public int Payments { get; set; }
    public decimal Total { get; set; }
    //Con correo y sin enviar
    public List<Guid> Pending { get; set; } = [];
}

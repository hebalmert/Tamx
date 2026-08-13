namespace Tamx.Domain.EntitiesPayrollDTO;

public class PayrollGenerateDTO
{
    public string PeriodName { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

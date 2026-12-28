namespace Tamx.Domain.EntitiesPayrollDTO;

public class PayrollListDTO
{
    public Guid PayrollPeriodId { get; set; }
    public DateTime DateCreated { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Employees { get; set; }
    public decimal Total { get; set; }
}

public class PayrollSummaryDTO
{
    public int ActiveEmployees { get; set; }
    public decimal MonthlySalaries { get; set; }
    public string? LastPeriodName { get; set; }
    public decimal LastTotal { get; set; }
}

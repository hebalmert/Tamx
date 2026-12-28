using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayrollDTO;

public class PayrollSettingDTO
{
    //0 = todavia no se ha escogido
    public PayrollFrequency Frequency { get; set; }
    public DayOfWeek PayDay { get; set; }

    //La semanal necesita ademas el dia de pago
    public bool IsComplete => Enum.IsDefined(Frequency)
        && (Frequency != PayrollFrequency.Weekly || PayDay is DayOfWeek.Friday or DayOfWeek.Saturday);
}

public class PayrollPreviewDTO
{
    public PayrollFrequency Frequency { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool AlreadyGenerated { get; set; }
    public decimal Total { get; set; }
    public List<PayrollLineDTO> Lines { get; set; } = [];
}

public class PayrollViewDTO
{
    public string PeriodName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Total { get; set; }
    public List<PayrollLineDTO> Lines { get; set; } = [];
}

public class PayrollLineDTO
{
    public Guid PayrollDetailId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Email { get; set; }
    public decimal MonthlySalary { get; set; }
    public decimal Amount { get; set; }
}

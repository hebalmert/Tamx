namespace Tamx.DomainLogic.EntitiesSoftDTO;

public enum CashMovementKind
{
    Income = 1,
    Deposit = 2,
    Technician = 3,
    Payroll = 4
}

public class CashReportDTO
{
    public string CorporationName { get; set; } = string.Empty;
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal MoneyIn { get; set; }
    public decimal MoneyOut { get; set; }
    public decimal Balance { get; set; }
    public List<CashMethodDTO> Methods { get; set; } = [];
    public List<CashLineDTO> Lines { get; set; } = [];
}

public class CashMethodDTO
{
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}

public class CashLineDTO
{
    //Ya en la hora del usuario
    public DateTime Date { get; set; }
    public CashMovementKind Kind { get; set; }
    public string KindName { get; set; } = string.Empty;
    public string Who { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public int Method { get; set; }
    public string MethodName { get; set; } = string.Empty;
    public string? RegisteredBy { get; set; }
    //Negativo cuando sale dinero
    public decimal Amount { get; set; }
}

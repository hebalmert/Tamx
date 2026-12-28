namespace Tamx.Domain.EntitiesSoftDTO;

public class CxCBillListDTO
{
    public Guid CxCBillId { get; set; }
    public DateTime DateCreated { get; set; }
    public string? CollectionNumber { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public string? Plate { get; set; }
    public decimal Total { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public bool HasPayments => PaidAmount > 0 || DiscountAmount > 0;
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public bool Cancelled { get; set; }
}

//Lo pendiente es lo que se debe en este momento; lo recaudado es solo de hoy
public class CxCSummaryDTO
{
    public decimal Pending { get; set; }
    public int OpenAccounts { get; set; }
    public decimal CollectedToday { get; set; }
}

namespace Tamx.DomainLogic.EntitiesSoftDTO;

public class PaymentTicketDTO
{
    public string CorporationName { get; set; } = string.Empty;
    public string? CorporationDocument { get; set; }
    public string? CorporationAddress { get; set; }
    public string? CorporationPhone { get; set; }
    public byte[]? Logo { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public string? CollectionNumber { get; set; }
    public string? Vehicle { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal Discount { get; set; }
    public decimal Balance { get; set; }
    public bool PaidInFull { get; set; }
    public string? ReceivedBy { get; set; }
    public List<PaymentTicketLineDTO> Payments { get; set; } = [];
}

public class PaymentTicketLineDTO
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

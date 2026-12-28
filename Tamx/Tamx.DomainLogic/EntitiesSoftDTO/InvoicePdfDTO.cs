namespace Tamx.DomainLogic.EntitiesSoftDTO;

public class InvoicePdfDTO
{
    public string CorporationName { get; set; } = string.Empty;
    public string? CorporationDocument { get; set; }
    public string? CorporationAddress { get; set; }
    public string? CorporationPhone { get; set; }
    public byte[]? Logo { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int WorkOrderNumber { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? ClientDocument { get; set; }
    public string Vehicle { get; set; } = string.Empty;
    public List<InvoiceLinePdfDTO> Lines { get; set; } = [];
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance { get; set; }
}

public class InvoiceLinePdfDTO
{
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

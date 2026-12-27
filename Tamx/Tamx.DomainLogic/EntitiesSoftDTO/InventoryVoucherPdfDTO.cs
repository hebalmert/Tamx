namespace Tamx.DomainLogic.EntitiesSoftDTO;

//Datos del comprobante de traslado o de baja. No se guarda: se genera al pedirlo
public class InventoryVoucherPdfDTO
{
    public string CorporationName { get; set; } = string.Empty;
    public string? CorporationDocument { get; set; }
    public string? CorporationAddress { get; set; }
    public string? CorporationPhone { get; set; }
    public byte[]? Logo { get; set; }
    public bool IsTransfer { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string? FromStorage { get; set; }
    public string? ToStorage { get; set; }
    public string? Responsible { get; set; }
    public string? RecordedBy { get; set; }
    public string? Product { get; set; }
    public string? Category { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
}

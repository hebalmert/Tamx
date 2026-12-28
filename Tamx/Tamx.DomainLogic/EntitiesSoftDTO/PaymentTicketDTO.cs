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
    public string Title { get; set; } = string.Empty;
    public List<PaymentTicketRowDTO> Rows { get; set; } = [];
    public decimal PreviousBalance { get; set; }
    public decimal Discount { get; set; }
    public decimal Balance { get; set; }
    //La nomina no lleva saldos
    public bool HideBalances { get; set; }
    public bool PaidInFull { get; set; }
    //Quien lo atendio, ya con su etiqueta ("Recibido por ..." o "Pagado por ...")
    public string? Footer { get; set; }
    public string? Thanks { get; set; }
    //Si viene, se deja una linea para firmar
    public string? SignatureLabel { get; set; }
    public List<PaymentTicketLineDTO> Payments { get; set; } = [];
}

public class PaymentTicketRowDTO
{
    public string Label { get; set; } = string.Empty;
    public string? Value { get; set; }
}

public class PaymentTicketLineDTO
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

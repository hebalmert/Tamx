namespace Tamx.Domain.EntitiesSoftDTO;

public class SellListDTO
{
    public Guid SellId { get; set; }
    public DateTime DateCreated { get; set; }
    public string? InvoiceNumber { get; set; }
    public int WorkOrderNumber { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public string? Plate { get; set; }
    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public bool Paid { get; set; }
    public bool Cancelled { get; set; }

    //Cuenta por cobrar que todavia tiene saldo
    public Guid? CxCBillId { get; set; }
}

public class SellViewDTO : SellListDTO
{
    public string? ClientDocument { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
    public string? Color { get; set; }
    public string? RegisteredByName { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TotalTax { get; set; }
    public List<SellLineDTO> Lines { get; set; } = [];
}

public class SellLineDTO
{
    public string Name { get; set; } = string.Empty;
    public bool IsPart { get; set; }
    public string? Instructions { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

namespace Tamx.DomainLogic.EntitiesSoftDTO;

public class WorkOrderAcceptancePdfDTO
{
    public string CorporationName { get; set; } = string.Empty;
    public int WorkOrderNumber { get; set; }
    public DateTime ServiceDate { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ClientDocument { get; set; } = string.Empty;
    public string ClientPhone { get; set; } = string.Empty;
    public string Vehicle { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<WorkOrderAcceptanceItemDTO> Items { get; set; } = [];
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public int? Mileage { get; set; }
    public int? FuelLevel { get; set; }
    public string? DamageNotes { get; set; }
    public List<WorkOrderAcceptancePhotoDTO> Photos { get; set; } = [];
    public List<WorkOrderAcceptanceWorkDTO> Work { get; set; } = [];
}

//Una fila del trabajo realizado: la foto de antes junto a la de despues
public class WorkOrderAcceptanceWorkDTO
{
    public string Service { get; set; } = string.Empty;
    public byte[]? Before { get; set; }
    public byte[]? After { get; set; }
}

public class WorkOrderAcceptancePhotoDTO
{
    public string Label { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
    public DateTime DateCreated { get; set; }
}

public class WorkOrderAcceptanceItemDTO
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
}

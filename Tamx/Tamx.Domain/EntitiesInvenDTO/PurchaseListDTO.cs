using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesInvenDTO;

//Fila de la lista de compras: el total llega calculado, sin las lineas
public class PurchaseListDTO
{
    public Guid PurchaseId { get; set; }

    public int PurchaseNumber { get; set; }

    public DateTime PurchaseDate { get; set; }

    public string? SupplierName { get; set; }

    public string? InvoiceNumber { get; set; }

    public string? StorageName { get; set; }

    public PurchaseStatus Status { get; set; }

    public decimal Total { get; set; }
}

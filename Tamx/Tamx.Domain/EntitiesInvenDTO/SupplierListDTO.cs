namespace Tamx.Domain.EntitiesInvenDTO;

//Fila de la lista de proveedores
public class SupplierListDTO
{
    public Guid SupplierId { get; set; }

    public string? Name { get; set; }

    public string? DocumentName { get; set; }

    public string? Document { get; set; }

    public string? PhoneNumber { get; set; }

    public string? ContactName { get; set; }

    public bool Active { get; set; }
}

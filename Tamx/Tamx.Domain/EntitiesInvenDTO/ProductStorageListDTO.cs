namespace Tamx.Domain.EntitiesInvenDTO;

public class ProductStorageListDTO
{
    public Guid ProductStorageId { get; set; }
    public string StorageName { get; set; } = null!;
    public string? WorkshopName { get; set; }
    public bool Active { get; set; }
}

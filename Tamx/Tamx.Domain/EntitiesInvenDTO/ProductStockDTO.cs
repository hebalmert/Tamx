namespace Tamx.Domain.EntitiesInvenDTO;

//Fila de existencias: solo lo que pinta la pantalla
public class ProductStockDTO
{
    public Guid ProductId { get; set; }

    public Guid ProductCategoryId { get; set; }

    public string? ProductName { get; set; }

    public Guid ProductStorageId { get; set; }

    public string? StorageName { get; set; }

    public decimal Stock { get; set; }
}

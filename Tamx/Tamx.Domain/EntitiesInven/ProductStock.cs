using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesDent;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesInven;

public class ProductStock
{
    public Guid ProductStockId { get; set; }
    public Guid ProductId { get; set; }
    public Guid ProductStorageId { get; set; }

    [Range(0, 999999999999.99)]
    public decimal Stock { get; private set; }

    public int CorporationId { get; set; }

    public Product? Product { get; set; }
    public ProductStorage? ProductStorage { get; set; }
    public Corporation? Corporation { get; set; }

    public void AddStock(decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
        }

        Stock += quantity;
    }

    public void ReduceStock(decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
        }

        if (Stock < quantity)
        {
            throw new InvalidOperationException("No hay suficiente inventario disponible en la bodega seleccionada.");
        }

        Stock -= quantity;
    }
}

namespace Tamx.DomainLogic.Pagination;

//Filtros de existencias y movimientos. El producto viaja en GuidId
public class InventoryFilterDTO : PaginationDTO
{
    public Guid? ProductStorageId { get; set; }

    //0 = todos los tipos
    public int MovementType { get; set; }
}

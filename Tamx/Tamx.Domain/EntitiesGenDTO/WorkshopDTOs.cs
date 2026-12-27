using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.Domain.EntitiesGenDTO;

public class WorkshopListDTO
{
    public Guid WorkshopId { get; set; }
    public string Name { get; set; } = null!;
    public string? Address { get; set; }
    public string Phone { get; set; } = string.Empty;
    public List<string> Warehouses { get; set; } = [];
    public int People { get; set; }
    public bool Active { get; set; }
}

//El taller en el que esta parado el usuario y los que puede escoger
public class WorkshopSessionDTO
{
    public Guid CurrentId { get; set; }
    public bool CanChange { get; set; }
    public List<GuidItemModel> Workshops { get; set; } = [];
}

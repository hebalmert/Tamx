using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.Domain.EntitiesSoftDTO;

public class WorkOrderFormDataDTO
{
    public IEnumerable<GuidItemModel> Clients { get; set; } = [];
    public IEnumerable<GuidItemModel> Vehicles { get; set; } = [];
    public IEnumerable<IntItemModel> Priorities { get; set; } = [];
    public IEnumerable<IntItemModel> Statuses { get; set; } = [];
}

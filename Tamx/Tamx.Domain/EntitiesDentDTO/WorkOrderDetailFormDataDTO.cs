using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.Domain.EntitiesDentDTO;

public class WorkOrderDetailFormDataDTO
{
    public IEnumerable<ServiceClient> Services { get; set; } = [];
    public IEnumerable<Product> Products { get; set; } = [];
    public IEnumerable<ProductStorage> ProductStorages { get; set; } = [];
    public IEnumerable<ShadeOption> ShadeOptions { get; set; } = [];
    public IEnumerable<GuidItemModel> Technicians { get; set; } = [];
}

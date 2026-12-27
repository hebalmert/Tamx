using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesInven;

public interface IInventoryCommandService
{
    Task<ActionResponse<Guid>> TransferAsync(InventoryTransferDTO model, string username);
    Task<ActionResponse<Guid>> WriteOffAsync(InventoryWriteOffDTO model, string username);
}

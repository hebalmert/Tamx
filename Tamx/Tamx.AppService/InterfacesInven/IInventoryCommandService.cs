using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesInven;

public interface IInventoryCommandService
{
    Task<ActionResponse<bool>> TransferAsync(InventoryTransferDTO model, string username);
    Task<ActionResponse<bool>> WriteOffAsync(InventoryWriteOffDTO model, string username);
}

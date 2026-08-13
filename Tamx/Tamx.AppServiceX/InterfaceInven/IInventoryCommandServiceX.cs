using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IInventoryCommandServiceX
{
    Task<ActionResponse<bool>> TransferAsync(InventoryTransferDTO model, string username);
    Task<ActionResponse<bool>> WriteOffAsync(InventoryWriteOffDTO model, string username);
}
